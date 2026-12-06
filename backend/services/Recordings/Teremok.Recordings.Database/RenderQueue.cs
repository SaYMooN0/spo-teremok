using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using Teremok.Recordings.Core;
using Teremok.SharedDatabase;

namespace Teremok.Recordings.Database;

internal sealed partial class RecordingsRepository
{
    private const int MaxRunning = 4;
    private const int MaxAttempts = 3;
    private const int LeaseSeconds = 60;
    private const string LeaseProjection = """
        id AS "Id", format AS "Format", manifest::text AS "Manifest", attempt AS "Attempt",
        correlation_id AS "CorrelationId", lease_token AS "LeaseToken",
        reported_lease_token AS "ReportedLeaseToken", reported_result AS "ReportedResult",
        coalesce(status = 'Running' AND lease_until > clock_timestamp(), false) AS "Active"
        """;

    public async Task<RenderClaim?> Claim(CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        // All claims share this lock in the Recordings database. Heartbeats and reports lock only their job.
        await connection.ExecuteAsync(new CommandDefinition("SELECT pg_advisory_xact_lock(57126392)", transaction: transaction,
            cancellationToken: ct));

        var expiredSql = $"""
            SELECT {LeaseProjection}
            FROM render_jobs WHERE status = 'Running' AND lease_until <= clock_timestamp()
            ORDER BY lease_until, id FOR UPDATE SKIP LOCKED
            """;
        var expired = await connection.QueryAsync<LeaseRow>(new CommandDefinition(expiredSql, transaction: transaction,
            cancellationToken: ct));
        const string expiredCode = "recordings.lease_expired";
        foreach (var job in expired) {
            await RecordFailure(connection, transaction, job, job.Attempt < MaxAttempts, expiredCode, ct);
        }

        var leaseToken = Guid.NewGuid();
        var claimSql = $"""
            WITH candidate AS (
                SELECT id FROM render_jobs
                WHERE status = 'Queued' AND next_attempt_at <= clock_timestamp()
                    AND (SELECT count(*) FROM render_jobs WHERE status = 'Running') < @MaxRunning
                ORDER BY next_attempt_at, created_at, id LIMIT 1 FOR UPDATE SKIP LOCKED
            )
            UPDATE render_jobs SET status = 'Running', attempt = attempt + 1, lease_token = @LeaseToken,
                lease_until = clock_timestamp() + make_interval(secs => @LeaseSeconds)
            WHERE id = (SELECT id FROM candidate)
            RETURNING {LeaseProjection}
            """;
        var claimed = await connection.QuerySingleOrDefaultAsync<LeaseRow>(new CommandDefinition(claimSql,
            new { MaxRunning, LeaseToken = leaseToken, LeaseSeconds }, transaction, cancellationToken: ct));
        var result = claimed is null ? null : new RenderClaim(claimed.Id, leaseToken, claimed.Format, Parts(claimed));
        await transaction.CommitAsync(ct);
        foreach (var job in expired) {
            LogFailure(job, job.Attempt < MaxAttempts, expiredCode);
        }
        if (claimed is not null) {
            logger.LogInformation("[{LogKind}] Render started {RenderId}, attempt {Attempt}, request {CorrelationId}",
                "business", claimed.Id, claimed.Attempt, claimed.CorrelationId);
        }
        return result;
    }

    public async Task<bool> Heartbeat(Guid id, Guid leaseToken, CancellationToken ct) {
        const string sql = """
            UPDATE render_jobs SET lease_until = clock_timestamp() + make_interval(secs => @LeaseSeconds)
            WHERE id = @Id AND status = 'Running' AND lease_token = @LeaseToken AND lease_until > clock_timestamp()
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition(sql, new {
            Id = id,
            LeaseToken = leaseToken,
            LeaseSeconds
        }, cancellationToken: ct)) == 1;
    }

    public async Task<LeaseResult> Complete(Guid id, Guid leaseToken, OutputMetadata[] outputs, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var job = await LockJob(connection, transaction, id, ct);
        if (job is null) {
            return LeaseResult.Lost;
        }
        if (job.ReportedLeaseToken == leaseToken && job.ReportedResult == "Succeeded") {
            return LeaseResult.Applied;
        }
        if (!job.Active || job.LeaseToken != leaseToken) {
            return LeaseResult.Lost;
        }

        var parts = Parts(job);
        var ordered = outputs.OrderBy(output => output.Index).ToArray();
        if (parts.Length != ordered.Length ||
            ordered.Where((output, index) => output.Index != index || output.DurationMs <= 0 || output.ByteSize <= 0).Any()) {
            return LeaseResult.InvalidOutputs;
        }

        const string finish = """
            UPDATE render_jobs SET status = 'Succeeded', completed_at = clock_timestamp(),
                reported_lease_token = lease_token, reported_result = 'Succeeded', lease_token = NULL, lease_until = NULL
            WHERE id = @Id;
            INSERT INTO render_outputs(job_id, position, segment_id, object_key, format, duration_ms, byte_size)
            SELECT @Id, p.position, p.segment_id, p.object_key, @Format, p.duration_ms, p.byte_size
            FROM unnest(@Positions, @SegmentIds, @ObjectKeys, @Durations, @Sizes)
                AS p(position, segment_id, object_key, duration_ms, byte_size)
            """;
        await connection.ExecuteAsync(new CommandDefinition(finish, new {
            Id = id,
            job.Format,
            Positions = parts.Select(part => part.Index).ToArray(),
            SegmentIds = parts.Select(part => part.SegmentId).ToArray(),
            ObjectKeys = parts.Select(part => part.ObjectKey).ToArray(),
            Durations = ordered.Select(output => output.DurationMs).ToArray(),
            Sizes = ordered.Select(output => output.ByteSize).ToArray()
        }, transaction, cancellationToken: ct));
        await Outbox.Add(connection, transaction, "RenderCompleted", id, new { RenderId = id }, job.CorrelationId, ct);
        await transaction.CommitAsync(ct);
        logger.LogInformation(
            "[{LogKind}] Render succeeded {RenderId}, attempt {Attempt}, {OutputCount} outputs, request {CorrelationId}",
            "business", id, job.Attempt, ordered.Length, job.CorrelationId);
        return LeaseResult.Applied;
    }

    public async Task<LeaseResult> Fail(Guid id, Guid leaseToken, bool transient, string errorCode, CancellationToken ct) {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var job = await LockJob(connection, transaction, id, ct);
        if (job is null) {
            return LeaseResult.Lost;
        }
        if (job.ReportedLeaseToken == leaseToken && job.ReportedResult is "Queued" or "Failed") {
            return LeaseResult.Applied;
        }
        if (!job.Active || job.LeaseToken != leaseToken) {
            return LeaseResult.Lost;
        }
        var retry = transient && job.Attempt < MaxAttempts;
        await RecordFailure(connection, transaction, job, retry, errorCode, ct);
        await transaction.CommitAsync(ct);
        LogFailure(job, retry, errorCode);
        return LeaseResult.Applied;
    }

    private void LogFailure(LeaseRow job, bool retry, string errorCode) {
        if (retry) {
            logger.LogWarning(
                "[{LogKind}] Render scheduled for retry {RenderId}, attempt {Attempt}, error {ErrorCode}, request {CorrelationId}",
                "business", job.Id, job.Attempt, errorCode, job.CorrelationId);
        }
        else {
            logger.LogError("[{LogKind}] Render failed {RenderId}, attempt {Attempt}, error {ErrorCode}, request {CorrelationId}",
                "business", job.Id, job.Attempt, errorCode, job.CorrelationId);
        }
    }

    private static Task<LeaseRow?> LockJob(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id,
        CancellationToken ct) {
        var sql = $"""
            WITH locked AS MATERIALIZED (SELECT * FROM render_jobs WHERE id = @Id FOR UPDATE)
            SELECT {LeaseProjection} FROM locked
            """;
        return connection.QuerySingleOrDefaultAsync<LeaseRow>(new CommandDefinition(sql, new { Id = id },
            transaction, cancellationToken: ct));
    }

    private static async Task RecordFailure(NpgsqlConnection connection, NpgsqlTransaction transaction, LeaseRow job,
        bool retry, string errorCode, CancellationToken ct) {
        const string sql = """
            UPDATE render_jobs SET status = @Status,
                next_attempt_at = clock_timestamp() + make_interval(secs => @DelaySeconds),
                error_code = @ErrorCode, completed_at = CASE WHEN @Retry THEN NULL ELSE clock_timestamp() END,
                reported_lease_token = lease_token, reported_result = @Status, lease_token = NULL, lease_until = NULL
            WHERE id = @Id;
            INSERT INTO object_deletions(object_key, next_attempt_at)
            SELECT key, clock_timestamp() + interval '2 hours' FROM unnest(@ObjectKeys) AS t(key)
            ON CONFLICT (object_key) DO NOTHING
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, new {
            job.Id,
            Status = retry ? "Queued" : "Failed",
            DelaySeconds = job.Attempt == 1 ? 5 : 20,
            ErrorCode = retry ? null : errorCode,
            Retry = retry,
            ObjectKeys = Parts(job).Select(part => part.ObjectKey).ToArray()
        }, transaction, cancellationToken: ct));
        if (retry) {
            await Outbox.Add(connection, transaction, "RenderRequested", job.Id, new { RenderId = job.Id },
                job.CorrelationId, ct);
        }
        else {
            await Outbox.Add(connection, transaction, "RenderFailed", job.Id, new { RenderId = job.Id, ErrorCode = errorCode },
                job.CorrelationId, ct);
        }
    }

    private static ClaimedPart[] Parts(LeaseRow job) {
        var manifest = JsonSerializer.Deserialize<ManifestPart[]>(job.Manifest, JsonOptions) ??
            throw new InvalidOperationException("Missing render manifest.");
        return manifest.Select((part, index) => new ClaimedPart(index, part.SegmentId, part.InputKeys,
            $"renders/{job.Id:N}/{job.LeaseToken:N}/{index}.{job.Format}")).ToArray();
    }

    public async Task<IReadOnlyList<string>> GetObjectDeletions(CancellationToken ct) {
        const string sql = """
            SELECT object_key FROM object_deletions
            WHERE next_attempt_at <= clock_timestamp() ORDER BY next_attempt_at, object_key LIMIT 50
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return (await connection.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: ct))).AsList();
    }

    public async Task FinishObjectDeletion(string objectKey, bool succeeded, CancellationToken ct) {
        const string retrySql = """
            UPDATE object_deletions SET attempts = attempts + 1, next_attempt_at = clock_timestamp() + interval '5 minutes'
            WHERE object_key = @ObjectKey
            """;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(succeeded
            ? "DELETE FROM object_deletions WHERE object_key = @ObjectKey" : retrySql,
            new { ObjectKey = objectKey }, cancellationToken: ct));
    }

    private sealed record LeaseRow(Guid Id, string Format, string Manifest, int Attempt, string CorrelationId,
        Guid? LeaseToken, Guid? ReportedLeaseToken, string? ReportedResult, bool Active);
}
