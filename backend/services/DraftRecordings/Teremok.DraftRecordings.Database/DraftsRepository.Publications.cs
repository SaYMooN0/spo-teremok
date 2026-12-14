using Dapper;
using Npgsql;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.ids;
using Teremok.SharedDatabase;

namespace Teremok.DraftRecordings.Database;

internal sealed partial class DraftsRepository
{
    private const string OperationColumns = "id AS Id, status AS Status, error_code AS ErrorCode, request_hash AS RequestHash";

    public async Task<PublicationOperation?> FindOperation(UserId owner, Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<PublicationOperation>(new CommandDefinition($"""
            SELECT {OperationColumns} FROM publication_operations WHERE owner_id = @Owner AND id = @Id
            """, new { Owner = owner.Value, Id = id }, cancellationToken: ct));
    }

    public async Task<PublicationOperation?> FindOperation(UserId owner, string idempotencyKey, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await FindOperation(connection, null, owner, idempotencyKey, ct);
    }

    private static Task<PublicationOperation?> FindOperation(
        NpgsqlConnection connection, NpgsqlTransaction? transaction, UserId owner, string idempotencyKey, CancellationToken ct) =>
        connection.QuerySingleOrDefaultAsync<PublicationOperation>(new CommandDefinition($"""
            SELECT {OperationColumns} FROM publication_operations WHERE owner_id = @Owner AND idempotency_key = @Key
            """, new { Owner = owner.Value, Key = idempotencyKey }, transaction, cancellationToken: ct));

    public async Task<PublicationOperation?> AddPublication(RolePublication publication, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var operation = await connection.QuerySingleOrDefaultAsync<PublicationOperation>(new CommandDefinition($"""
            INSERT INTO publication_operations(id, owner_id, role_id, status, delete_selected, idempotency_key, request_hash)
            VALUES (@Id, @Owner, @RoleId, 'Pending', @DeleteSelected, @IdempotencyKey, @RequestHash)
            ON CONFLICT (owner_id, idempotency_key) DO NOTHING
            RETURNING {OperationColumns}
            """, new {
            publication.Id,
            Owner = publication.OwnerId.Value,
            publication.RoleId,
            publication.DeleteSelected,
            publication.IdempotencyKey,
            publication.RequestHash
        }, transaction, cancellationToken: ct));
        if (operation is null) {
            return await FindOperation(connection, transaction, publication.OwnerId, publication.IdempotencyKey, ct);
        }

        var takeIds = publication.Items.Select(item => item.TakeId).ToArray();
        var survivingTakes = await connection.QueryAsync<Guid>(new CommandDefinition("""
            SELECT id FROM takes WHERE owner_id = @Owner AND id = ANY(@Ids)
            ORDER BY id FOR KEY SHARE
            """, new { Owner = publication.OwnerId.Value, Ids = takeIds }, transaction, cancellationToken: ct));
        if (survivingTakes.Count() != takeIds.Length) { return null; }

        await AdoptObjects(connection, transaction, publication.Items.Select(item => item.ObjectKey).ToArray(), ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO publication_items(operation_id, fragment_id, take_id, snapshot_key, duration_ms, format)
            SELECT @PublicationId, item.fragment_id, item.take_id, item.snapshot_key, item.duration_ms, item.format
            FROM unnest(@FragmentIds, @TakeIds, @SnapshotKeys, @Durations, @Formats)
                AS item(fragment_id, take_id, snapshot_key, duration_ms, format)
            """, new {
            PublicationId = publication.Id,
            FragmentIds = publication.Items.Select(item => item.FragmentId).ToArray(),
            TakeIds = takeIds,
            SnapshotKeys = publication.Items.Select(item => item.ObjectKey).ToArray(),
            Durations = publication.Items.Select(item => item.DurationMs).ToArray(),
            Formats = publication.Items.Select(item => item.Format).ToArray()
        }, transaction, cancellationToken: ct));

        await Outbox.Add(connection, transaction, "RolePublicationRequested", publication.Id, new {
            PublicationId = publication.Id,
            OwnerId = publication.OwnerId.Value,
            publication.DisplayName,
            publication.WorkId,
            publication.RoleId,
            Items = publication.Items.Select(item => new { item.FragmentId, item.ObjectKey, item.DurationMs, item.Format })
        }, correlationId, ct);
        await transaction.CommitAsync(ct);
        return operation;
    }

    public async Task CompletePublication(Guid eventId, Guid publicationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (!await Outbox.Accept(connection, transaction, "DraftRecordings.RolePublished", eventId, ct)) { return; }

        await connection.ExecuteAsync(new CommandDefinition("""
            WITH completed AS (
                UPDATE publication_operations SET status = 'Succeeded' WHERE id = @Id AND status = 'Pending'
                RETURNING id, owner_id, delete_selected
            ), cleared AS (
                DELETE FROM take_selections s USING completed c, publication_items i
                WHERE i.operation_id = c.id AND s.owner_id = c.owner_id AND s.take_id = i.take_id
                    AND NOT c.delete_selected
            ), removed AS (
                DELETE FROM takes
                USING completed, publication_items
                WHERE completed.delete_selected AND publication_items.operation_id = completed.id
                    AND takes.id = publication_items.take_id AND takes.owner_id = completed.owner_id
                RETURNING takes.object_key
            )
            INSERT INTO object_deletions(object_key) SELECT object_key FROM removed
            """, new { Id = publicationId }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
    }

    public async Task TrackObjects(string[] keys, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO object_deletions(object_key, next_attempt_at)
            SELECT key, now() + interval '1 day' FROM unnest(@Keys) AS source(key)
            """, new { Keys = keys }, cancellationToken: ct));
    }

    private static async Task AdoptObjects(
        NpgsqlConnection connection, NpgsqlTransaction transaction, string[] keys, CancellationToken ct) {
        var adopted = await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM object_deletions
            WHERE object_key = ANY(@Keys) AND next_attempt_at > now() AND attempts = 0
            """, new { Keys = keys }, transaction, cancellationToken: ct));
        if (adopted != keys.Length) { throw new InvalidOperationException("Staged audio expired before it was saved."); }
    }

    public async Task<IReadOnlyList<ObjectDeletion>> ClaimObjectDeletions(int limit, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<ObjectDeletion>(new CommandDefinition("""
            UPDATE object_deletions AS deletion SET attempts = deletion.attempts + 1,
                next_attempt_at = now() + make_interval(secs => LEAST(3600, 30 * (1 << LEAST(deletion.attempts, 7))))
            WHERE object_key IN (
                SELECT object_key FROM object_deletions WHERE next_attempt_at <= now()
                ORDER BY next_attempt_at, object_key LIMIT @Limit FOR UPDATE SKIP LOCKED
            )
            RETURNING object_key AS Key, attempts AS Attempts
            """, new { Limit = limit }, cancellationToken: ct));
        return rows.AsList();
    }

    public async Task CompleteObjectDeletion(ObjectDeletion deletion, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM object_deletions WHERE object_key = @Key AND attempts = @Attempts
            """, deletion, cancellationToken: ct));
    }
}
