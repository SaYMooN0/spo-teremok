using Dapper;
using Npgsql;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Database;

internal sealed partial class DraftsRepository(NpgsqlDataSource dataSource) : IDraftsRepository
{
    private const string TakeColumns = """
        id AS Id, owner_id AS OwnerId, work_id AS WorkId, role_id AS RoleId, fragment_id AS FragmentId,
        name AS Name, object_key AS ObjectKey, format AS Format, duration_ms AS DurationMs,
        byte_size AS ByteSize, created_at AS CreatedAt
        """;

    public async Task<TakePage> List(
        UserId owner, Guid roleId, Guid? fragmentId, TakeSort sort, bool descending, int limit, int offset, CancellationToken ct) {
        var column = sort switch {
            TakeSort.Date => "created_at",
            TakeSort.Duration => "duration_ms",
            TakeSort.Name => "lower(name)",
            _ => throw new ArgumentOutOfRangeException(nameof(sort))
        };
        var direction = descending ? "DESC" : "ASC";
        const string filter = """
            WHERE owner_id = @Owner AND role_id = @RoleId
              AND (CAST(@FragmentId AS uuid) IS NULL OR fragment_id = @FragmentId)
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        using var result = await connection.QueryMultipleAsync(new CommandDefinition($$"""
            SELECT count(*) AS Total,
                   greatest(count(*), max(substring(name FROM '^Дубль №([0-9]{1,15})$')::bigint)) + 1 AS NextNumber
            FROM takes {{filter}};
            SELECT {{TakeColumns}} FROM takes {{filter}}
            ORDER BY {{column}} {{direction}}, id {{direction}} LIMIT @Limit OFFSET @Offset;
            SELECT DISTINCT fragment_id FROM takes WHERE owner_id = @Owner AND role_id = @RoleId;
            SELECT t.id AS Id, t.fragment_id AS FragmentId, t.name AS Name
            FROM takes t JOIN take_selections s ON t.id = s.take_id
            WHERE t.owner_id = @Owner AND t.role_id = @RoleId;
            """, new { Owner = owner.Value, RoleId = roleId, FragmentId = fragmentId, Limit = limit, Offset = offset },
            transaction, cancellationToken: ct));
        var (total, nextNumber) = await result.ReadSingleAsync<(long, long)>();
        var items = (await result.ReadAsync<TakeRow>()).Select(row => row.ToTake()).ToArray();
        var recorded = (await result.ReadAsync<Guid>()).AsList();
        var selections = (await result.ReadAsync<SelectedTake>()).AsList();
        await transaction.CommitAsync(ct);
        return new TakePage(items, total, nextNumber, recorded, selections);
    }

    public async Task<Take?> Find(UserId owner, Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<TakeRow>(new CommandDefinition(
            $"SELECT {TakeColumns} FROM takes WHERE owner_id = @Owner AND id = @Id",
            new { Owner = owner.Value, Id = id }, cancellationToken: ct));
        return row?.ToTake();
    }

    public async Task<IReadOnlyList<Take>> FindSelected(
        UserId owner, Guid workId, Guid roleId, Guid[] ids, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<TakeRow>(new CommandDefinition($"""
            SELECT {TakeColumns} FROM takes
            WHERE owner_id = @Owner AND work_id = @WorkId AND role_id = @RoleId AND id = ANY(@Ids)
            """, new { Owner = owner.Value, WorkId = workId, RoleId = roleId, Ids = ids }, cancellationToken: ct));
        return rows.Select(row => row.ToTake()).ToArray();
    }

    public async Task Add(Take take, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await AdoptObjects(connection, transaction, [take.ObjectKey], ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO takes(id, owner_id, work_id, role_id, fragment_id, name, object_key, format, duration_ms, byte_size, created_at)
            VALUES (@Id, @Owner, @WorkId, @RoleId, @FragmentId, @Name, @ObjectKey, @Format, @DurationMs, @ByteSize, @CreatedAt);
            INSERT INTO take_selections(owner_id, fragment_id, take_id)
            VALUES (@Owner, @FragmentId, @Id)
            ON CONFLICT (owner_id, fragment_id) DO NOTHING;
            """, new {
            take.Id,
            Owner = take.OwnerId.Value,
            take.WorkId,
            take.RoleId,
            take.FragmentId,
            Name = take.Name.Value,
            take.ObjectKey,
            Format = take.Format.Value,
            take.DurationMs,
            take.ByteSize,
            take.CreatedAt
        }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
    }

    public async Task<bool> Select(UserId owner, Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var changed = await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO take_selections(owner_id, fragment_id, take_id)
            SELECT owner_id, fragment_id, id FROM takes WHERE owner_id = @Owner AND id = @Id FOR KEY SHARE
            ON CONFLICT (owner_id, fragment_id) DO UPDATE SET take_id = EXCLUDED.take_id
            """, new { Owner = owner.Value, Id = id }, cancellationToken: ct));
        return changed == 1;
    }

    public async Task Deselect(UserId owner, Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM take_selections WHERE owner_id = @Owner AND take_id = @Id
            """, new { Owner = owner.Value, Id = id }, cancellationToken: ct));
    }

    public async Task<Take?> Rename(UserId owner, Guid id, TakeName name, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<TakeRow>(new CommandDefinition($"""
            UPDATE takes SET name = @Name WHERE owner_id = @Owner AND id = @Id RETURNING {TakeColumns}
            """, new { Owner = owner.Value, Id = id, Name = name.Value }, cancellationToken: ct));
        return row?.ToTake();
    }

    public async Task<bool> Delete(UserId owner, Guid id, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var queued = await connection.ExecuteAsync(new CommandDefinition("""
            WITH removed AS (
                DELETE FROM takes WHERE owner_id = @Owner AND id = @Id RETURNING object_key
            )
            INSERT INTO object_deletions(object_key) SELECT object_key FROM removed
            """, new { Owner = owner.Value, Id = id }, cancellationToken: ct));
        return queued == 1;
    }

    public async Task<long> Count(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT count(*) FROM takes", cancellationToken: ct));
    }

    private sealed record TakeRow(
        Guid Id, Guid OwnerId, Guid WorkId, Guid RoleId, Guid FragmentId, string Name, string ObjectKey,
        string Format, long DurationMs, long ByteSize, DateTime CreatedAt)
    {
        public Take ToTake() => new(Id, UserId.Create(OwnerId).AsSuccess(), WorkId, RoleId, FragmentId,
            TakeName.Create(Name).AsSuccess(), ObjectKey, AudioFormat.Create(Format).AsSuccess(), DurationMs, ByteSize, CreatedAt);
    }
}
