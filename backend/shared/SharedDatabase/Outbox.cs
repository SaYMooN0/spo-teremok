using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.SharedCore.messaging;

namespace Teremok.SharedDatabase;

public static class Outbox
{
    public static IServiceCollection AddPostgresOutbox(this IServiceCollection services) =>
        services.AddSingleton<IOutboxRepository, OutboxRepository>();

    public static Task Add(NpgsqlConnection connection, NpgsqlTransaction transaction, string type,
        Guid aggregateId, object payload, string correlationId, CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO outbox (id,type,version,aggregate_id,payload,occurred_at,correlation_id)
            VALUES (@id,@type,1,@aggregateId,CAST(@payload AS jsonb),clock_timestamp(),@correlationId)
            """, new { id = Guid.NewGuid(), type, aggregateId, payload = JsonSerializer.Serialize(payload, KafkaEvent.Json), correlationId },
            transaction, cancellationToken: ct));

    public static async Task<bool> Accept(NpgsqlConnection connection, NpgsqlTransaction transaction,
        string consumer, Guid eventId, CancellationToken ct) =>
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO inbox (consumer,event_id) VALUES (@consumer,@eventId) ON CONFLICT DO NOTHING
            """, new { consumer, eventId }, transaction, cancellationToken: ct)) == 1;
}

internal sealed class OutboxRepository(NpgsqlDataSource database) : IOutboxRepository
{
    private const long DispatcherLock = 81742210692;

    public async Task<IAsyncDisposable?> TryAcquire(CancellationToken ct) {
        var connection = await database.OpenConnectionAsync(ct);
        try {
            var acquired = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                "SELECT pg_try_advisory_lock(@DispatcherLock)", new { DispatcherLock }, cancellationToken: ct));
            if (acquired) { return new DispatcherLease(connection); }
        }
        catch {
            await connection.DisposeAsync();
            throw;
        }
        await connection.DisposeAsync();
        return null;
    }

    private sealed class DispatcherLease(NpgsqlConnection connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() {
            await using (connection) {
                await connection.ExecuteAsync("SELECT pg_advisory_unlock(@DispatcherLock)", new { DispatcherLock });
            }
        }
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPending(int limit, CancellationToken ct) {
        await using var connection = await database.OpenConnectionAsync(ct);
        var messages = await connection.QueryAsync<OutboxRow>(new CommandDefinition("""
            SELECT id AS EventId, type AS Type, version AS Version, aggregate_id AS AggregateId,
                   occurred_at AS OccurredAt, correlation_id AS CorrelationId, payload::text AS PayloadJson
              FROM outbox AS o
             WHERE published_at IS NULL AND next_attempt_at <= now()
               AND NOT EXISTS (
                 SELECT 1 FROM outbox AS earlier
                  WHERE earlier.published_at IS NULL AND earlier.aggregate_id = o.aggregate_id
                    AND (earlier.occurred_at, earlier.id) < (o.occurred_at, o.id)
               )
             ORDER BY occurred_at, id LIMIT @limit
            """, new { limit }, cancellationToken: ct));
        return messages.Select(row => new OutboxMessage(row.EventId, row.Type, row.Version, row.AggregateId,
            new DateTimeOffset(row.OccurredAt), row.CorrelationId, row.PayloadJson)).ToArray();
    }

    public async Task MarkPublished(Guid eventId, CancellationToken ct) {
        await using var connection = await database.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE outbox SET published_at = now() WHERE id = @eventId",
            new { eventId }, cancellationToken: ct));
    }

    public async Task ScheduleRetry(Guid eventId, DateTimeOffset nextAttemptAt, CancellationToken ct) {
        await using var connection = await database.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE outbox SET attempts = attempts + 1,
                next_attempt_at = GREATEST(@nextAttemptAt, now() + make_interval(secs => LEAST(60, power(2, LEAST(attempts,6)))))
             WHERE id = @eventId
            """, new { eventId, nextAttemptAt }, cancellationToken: ct));
    }

    private sealed record OutboxRow(Guid EventId, string Type, int Version, Guid AggregateId,
        DateTime OccurredAt, string CorrelationId, string PayloadJson);
}
