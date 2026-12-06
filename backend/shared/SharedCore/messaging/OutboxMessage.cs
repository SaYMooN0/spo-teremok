namespace Teremok.SharedCore.messaging;

public sealed record OutboxMessage(
    Guid EventId, string Type, int Version, Guid AggregateId, DateTimeOffset OccurredAt,
    string CorrelationId, string PayloadJson);

public interface IOutboxRepository
{
    Task<IAsyncDisposable?> TryAcquire(CancellationToken ct);
    Task<IReadOnlyList<OutboxMessage>> GetPending(int limit, CancellationToken ct);
    Task MarkPublished(Guid eventId, CancellationToken ct);
    Task ScheduleRetry(Guid eventId, DateTimeOffset nextAttemptAt, CancellationToken ct);
}
