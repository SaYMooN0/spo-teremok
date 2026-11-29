using System.Text.Json;
using Dapper;
using Npgsql;
using Teremok.Recordings.Core;
using Teremok.SharedCore.work;
using Teremok.SharedDatabase;

namespace Teremok.Recordings.Database;

internal sealed partial class RecordingsRepository(NpgsqlDataSource dataSource) : IRecordingsRepository
{
    private const string PublicationsConsumer = "recordings.role-publications";
    private const string DisplayNamesConsumer = "recordings.display-names";
    private const string JobsProjection = """
        j.id AS "Id", j.owner_id AS "OwnerId", j.work_id AS "WorkId",
        coalesce(u.display_name, j.display_name) AS "DisplayName",
        j.status AS "Status", j.format AS "Format", j.split_by_segment AS "SplitBySegment",
        j.error_code AS "ErrorCode", j.created_at AS "CreatedAt", j.completed_at AS "CompletedAt"
        """;
    private const string OutputsProjection = """
        o.job_id AS "JobId", o.position AS "Index", o.segment_id AS "SegmentId", o.object_key AS "ObjectKey",
        o.format AS "Format", o.duration_ms AS "DurationMs", o.byte_size AS "ByteSize"
        """;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishRole(RolePublication publication, Guid eventId, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (!await Outbox.Accept(connection, transaction, PublicationsConsumer, eventId, ct)) {
            return;
        }

        const string insert = """
            INSERT INTO published_roles(id, owner_id, display_name, work_id, role_id)
            VALUES (@PublicationId, @OwnerId, @DisplayName, @WorkId, @RoleId)
            ON CONFLICT (id) DO NOTHING
            """;
        var inserted = await connection.ExecuteAsync(new CommandDefinition(insert, publication, transaction,
            cancellationToken: ct));
        if (inserted == 1) {
            const string insertItems = """
                INSERT INTO published_role_items(publication_id, fragment_id, object_key, duration_ms, format)
                SELECT @PublicationId, * FROM unnest(@FragmentIds, @Keys, @Durations, @Formats)
                """;
            await connection.ExecuteAsync(new CommandDefinition(insertItems, new {
                publication.PublicationId,
                FragmentIds = publication.Items.Select(item => item.FragmentId).ToArray(),
                Keys = publication.Items.Select(item => item.ObjectKey).ToArray(),
                Durations = publication.Items.Select(item => item.DurationMs).ToArray(),
                Formats = publication.Items.Select(item => item.Format).ToArray()
            }, transaction, cancellationToken: ct));
            await Outbox.Add(connection, transaction, "RolePublished", publication.PublicationId,
                new { publication.PublicationId }, correlationId, ct);
        }
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateDisplayName(DisplayNameChanged change, Guid eventId, DateTimeOffset occurredAt,
        CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        if (!await Outbox.Accept(connection, transaction, DisplayNamesConsumer, eventId, ct)) {
            return;
        }
        const string sql = """
            INSERT INTO user_display_names(user_id, display_name, occurred_at, event_id)
            VALUES (@UserId, @DisplayName, @OccurredAt, @EventId)
            ON CONFLICT (user_id) DO UPDATE SET display_name = excluded.display_name,
                occurred_at = excluded.occurred_at, event_id = excluded.event_id
            WHERE (user_display_names.occurred_at, user_display_names.event_id) <
                  (excluded.occurred_at, excluded.event_id)
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, new {
            change.UserId,
            change.DisplayName,
            OccurredAt = occurredAt,
            EventId = eventId
        }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
    }

    public async Task<Page<PublicationSummary>> ListPublications(Guid workId, Guid? roleId, PageRequest page,
        CancellationToken ct) {
        var sort = page.Sort == "displayName" ? "coalesce(u.display_name, p.display_name)" : "p.created_at";
        var direction = page.Ascending ? "ASC" : "DESC";
        var sql = $"""
            SELECT count(*) FROM published_roles p
              WHERE p.work_id = @WorkId AND (@RoleId::uuid IS NULL OR p.role_id = @RoleId);
            SELECT p.id AS "Id", p.work_id AS "WorkId", p.role_id AS "RoleId",
                coalesce(u.display_name, p.display_name) AS "DisplayName", p.created_at AS "CreatedAt"
            FROM published_roles p LEFT JOIN user_display_names u ON u.user_id = p.owner_id
            WHERE p.work_id = @WorkId AND (@RoleId::uuid IS NULL OR p.role_id = @RoleId)
            ORDER BY {sort} {direction}, p.id {direction} LIMIT @Limit OFFSET @Offset
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, new {
            WorkId = workId,
            RoleId = roleId,
            page.Limit,
            page.Offset
        }, transaction, cancellationToken: ct));
        var total = await grid.ReadSingleAsync<long>();
        var rows = (await grid.ReadAsync<PublicationRow>()).AsList();
        await transaction.CommitAsync(ct);
        return new Page<PublicationSummary>(rows.Select(row => new PublicationSummary(
            row.Id, row.WorkId, row.RoleId, row.DisplayName, row.CreatedAt)).ToArray(), total);
    }

    public async Task<CreationResult?> FindCreation(Guid ownerId, string idempotencyKey, string requestHash,
        CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await FindCreation(connection, null, ownerId, idempotencyKey, requestHash, ct);
    }

    public async Task<CreationResult> CreateRender(Guid ownerId, string displayName, string idempotencyKey,
        string requestHash, RenderCreation creation, PublishedContent content, string correlationId, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        const string lockKey = """
            SELECT pg_advisory_xact_lock(hashtextextended(@OwnerId::text || ':' || @IdempotencyKey, 0))
            """;
        await connection.ExecuteAsync(new CommandDefinition(lockKey, new {
            OwnerId = ownerId,
            IdempotencyKey = idempotencyKey
        }, transaction, cancellationToken: ct));
        var existing = await FindCreation(connection, transaction, ownerId, idempotencyKey, requestHash, ct);
        if (existing is not null) {
            return existing;
        }

        const string selectionsSql = """
            SELECT id AS "Id", role_id AS "RoleId"
            FROM published_roles WHERE work_id = @WorkId AND id = ANY(@PublicationIds);
            SELECT i.publication_id AS "PublicationId", i.fragment_id AS "FragmentId", i.object_key AS "ObjectKey"
            FROM published_role_items i JOIN published_roles p ON p.id = i.publication_id
            WHERE p.work_id = @WorkId AND p.id = ANY(@PublicationIds)
            """;
        Dictionary<Guid, Guid> selections;
        Dictionary<(Guid, Guid), string> keys;
        using (var result = await connection.QueryMultipleAsync(new CommandDefinition(selectionsSql, new {
            creation.WorkId,
            creation.PublicationIds
        }, transaction, cancellationToken: ct))) {
            var rows = (await result.ReadAsync<SelectionRow>()).AsList();
            var items = await result.ReadAsync<SelectionItem>();
            if (rows.Count != creation.PublicationIds.Length ||
                !rows.Select(row => row.RoleId).Order().SequenceEqual(content.Roles.Select(role => role.Id).Order())) {
                return new CreationResult(null, "recordings.invalid_selections");
            }
            selections = rows.ToDictionary(row => row.RoleId, row => row.Id);
            keys = items.ToDictionary(item => (item.PublicationId, item.FragmentId), item => item.ObjectKey);
        }

        var parts = new List<ManifestPart>();
        foreach (var segment in content.Segments) {
            var inputKeys = new List<string>();
            foreach (var fragment in segment.Fragments) {
                if (!selections.TryGetValue(fragment.RoleId, out var publicationId) ||
                    !keys.TryGetValue((publicationId, fragment.Id), out var key)) {
                    return new CreationResult(null, "recordings.incomplete_publication");
                }
                inputKeys.Add(key);
            }
            if (inputKeys.Count == 0) {
                return new CreationResult(null, "recordings.incomplete_publication");
            }
            parts.Add(new ManifestPart(segment.Id, inputKeys.ToArray()));
        }
        if (parts.Count == 0 || parts.Sum(part => part.InputKeys.Length) != keys.Count) {
            return new CreationResult(null, "recordings.incomplete_publication");
        }

        ManifestPart[] manifest = creation.SplitBySegment ? parts.ToArray() :
            [new ManifestPart(null, parts.SelectMany(part => part.InputKeys).ToArray())];
        var id = Guid.NewGuid();
        const string insert = """
            INSERT INTO render_jobs(id, owner_id, work_id, display_name, status, format, split_by_segment,
                idempotency_key, request_hash, manifest, correlation_id)
            VALUES (@Id, @OwnerId, @WorkId, @DisplayName, 'Queued', @Format, @SplitBySegment,
                @IdempotencyKey, @RequestHash, CAST(@Manifest AS jsonb), @CorrelationId)
            ON CONFLICT (owner_id, idempotency_key) DO NOTHING
            """;
        var inserted = await connection.ExecuteAsync(new CommandDefinition(insert, new {
            Id = id,
            OwnerId = ownerId,
            creation.WorkId,
            DisplayName = displayName,
            creation.Format,
            creation.SplitBySegment,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            Manifest = JsonSerializer.Serialize(manifest, JsonOptions),
            CorrelationId = correlationId
        }, transaction, cancellationToken: ct));
        if (inserted == 0) {
            return await FindCreation(connection, transaction, ownerId, idempotencyKey, requestHash, ct) ??
                throw new InvalidOperationException("Idempotent render creation lost its original job.");
        }

        const string insertSelections = """
            INSERT INTO render_selections(job_id, role_id, publication_id)
            SELECT @Id, * FROM unnest(@RoleIds, @PublicationIds)
            """;
        await connection.ExecuteAsync(new CommandDefinition(insertSelections, new {
            Id = id,
            RoleIds = selections.Keys.ToArray(),
            PublicationIds = selections.Values.ToArray()
        }, transaction, cancellationToken: ct));
        await Outbox.Add(connection, transaction, "RenderRequested", id, new { RenderId = id }, correlationId, ct);
        await transaction.CommitAsync(ct);
        return new CreationResult(id, null);
    }

    private static async Task<CreationResult?> FindCreation(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        Guid ownerId, string idempotencyKey, string requestHash, CancellationToken ct) {
        const string sql = """
            SELECT id AS "Id", request_hash AS "RequestHash"
            FROM render_jobs WHERE owner_id = @OwnerId AND idempotency_key = @IdempotencyKey
            """;
        var existing = await connection.QuerySingleOrDefaultAsync<CreationRow>(new CommandDefinition(sql, new {
            OwnerId = ownerId,
            IdempotencyKey = idempotencyKey
        }, transaction, cancellationToken: ct));
        return existing is null ? null : existing.RequestHash == requestHash
            ? new CreationResult(existing.Id, null)
            : new CreationResult(null, "recordings.idempotency_conflict");
    }

    public async Task<RenderJob?> GetRender(Guid id, bool showPrivate, Guid? ownerId, CancellationToken ct) {
        var sql = $"""
            SELECT {JobsProjection}
            FROM render_jobs j LEFT JOIN user_display_names u ON u.user_id = j.owner_id
            WHERE j.id = @Id AND (j.status = 'Succeeded' OR (@ShowPrivate AND j.owner_id = @OwnerId));
            SELECT {OutputsProjection}
            FROM render_outputs o WHERE o.job_id = @Id ORDER BY o.position
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, new {
            Id = id,
            ShowPrivate = showPrivate,
            OwnerId = ownerId
        }, cancellationToken: ct));
        var row = await grid.ReadSingleOrDefaultAsync<JobRow>();
        var outputs = await grid.ReadAsync<OutputRow>();
        return row?.ToRenderJob(row.Status == "Succeeded" ? outputs : []);
    }

    public async Task<Page<RenderJob>> ListRenders(Guid? workId, Guid? ownerId, PageRequest page, CancellationToken ct) {
        const string filter = """
            (@WorkId::uuid IS NULL OR j.work_id = @WorkId)
            AND ((@OwnerId::uuid IS NULL AND j.status = 'Succeeded') OR j.owner_id = @OwnerId)
            """;
        var sort = page.Sort == "displayName" ? "coalesce(u.display_name, j.display_name)" : "j.created_at";
        var direction = page.Ascending ? "ASC" : "DESC";
        var sql = $"""
            SELECT count(*) FROM render_jobs j WHERE {filter};
            SELECT {JobsProjection}
            FROM render_jobs j LEFT JOIN user_display_names u ON u.user_id = j.owner_id
            WHERE {filter}
            ORDER BY {sort} {direction}, j.id {direction} LIMIT @Limit OFFSET @Offset
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        long total;
        List<JobRow> jobs;
        using (var grid = await connection.QueryMultipleAsync(new CommandDefinition(sql, new {
            WorkId = workId,
            OwnerId = ownerId,
            page.Limit,
            page.Offset
        }, transaction, cancellationToken: ct))) {
            total = await grid.ReadSingleAsync<long>();
            jobs = (await grid.ReadAsync<JobRow>()).AsList();
        }

        var succeeded = jobs.Where(job => job.Status == "Succeeded").Select(job => job.Id).ToArray();
        var outputs = Array.Empty<OutputRow>();
        if (succeeded.Length != 0) {
            var outputsSql = $"""
                SELECT {OutputsProjection} FROM render_outputs o WHERE o.job_id = ANY(@Ids) ORDER BY o.position
                """;
            outputs = (await connection.QueryAsync<OutputRow>(new CommandDefinition(outputsSql,
                new { Ids = succeeded }, transaction, cancellationToken: ct))).ToArray();
        }

        await transaction.CommitAsync(ct);
        var byJob = outputs.ToLookup(output => output.JobId);
        return new Page<RenderJob>(jobs.Select(job => job.ToRenderJob(byJob[job.Id])).ToArray(), total);
    }

    public async Task<RenderOutput?> GetOutput(Guid id, int index, CancellationToken ct) {
        var sql = $"""
            SELECT {OutputsProjection}
            FROM render_outputs o JOIN render_jobs j ON j.id = o.job_id
            WHERE j.id = @Id AND j.status = 'Succeeded' AND o.position = @Index
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<OutputRow>(new CommandDefinition(sql,
            new { Id = id, Index = index }, cancellationToken: ct));
        return row?.ToOutput();
    }

    public async Task<RecordingStatistics> GetStatistics(CancellationToken ct) {
        const string sql = """
            SELECT (SELECT count(*) FROM published_roles) AS "PublishedRoles", count(*) AS "Renders",
                count(*) FILTER (WHERE status = 'Queued') AS "Queued",
                count(*) FILTER (WHERE status = 'Running') AS "Running",
                count(*) FILTER (WHERE status = 'Failed') AS "Failed"
            FROM render_jobs
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleAsync<RecordingStatistics>(new CommandDefinition(sql, cancellationToken: ct));
    }

    private sealed record PublicationRow(Guid Id, Guid WorkId, Guid RoleId, string DisplayName, DateTime CreatedAt);
    private sealed record SelectionRow(Guid Id, Guid RoleId);
    private sealed record SelectionItem(Guid PublicationId, Guid FragmentId, string ObjectKey);
    private sealed record CreationRow(Guid Id, string RequestHash);
    private sealed record OutputRow(Guid JobId, int Index, Guid? SegmentId, string ObjectKey, string Format,
        long DurationMs, long ByteSize)
    {
        public RenderOutput ToOutput() => new(Index, SegmentId, ObjectKey, Format, DurationMs, ByteSize);
    }

    private sealed record JobRow(Guid Id, Guid OwnerId, Guid WorkId, string DisplayName, string Status, string Format,
        bool SplitBySegment, string? ErrorCode, DateTime CreatedAt, DateTime? CompletedAt)
    {
        public RenderJob ToRenderJob(IEnumerable<OutputRow> outputs) =>
            new(Id, OwnerId, WorkId, DisplayName, Status, Format, SplitBySegment, ErrorCode, CreatedAt, CompletedAt,
                outputs.Select(output => output.ToOutput()).ToArray());
    }
}
