using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.SharedCore.messaging;

namespace Teremok.SharedMessaging;

internal sealed class OutboxDispatcher(string brokers, IOutboxRepository repository,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        using var producer = new ProducerBuilder<string, string>(new ProducerConfig {
            BootstrapServers = brokers,
            EnableIdempotence = true,
            Acks = Acks.All,
            MessageTimeoutMs = 10000,
            MessageMaxBytes = 8388608
        }).Build();
        while (!stoppingToken.IsCancellationRequested) {
            try {
                await using var lease = await repository.TryAcquire(stoppingToken);
                if (lease is not null) { await Dispatch(producer, stoppingToken); }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception exception) {
                logger.LogError(exception, "Outbox dispatch loop failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private async Task Dispatch(IProducer<string, string> producer, CancellationToken ct) {
        foreach (var row in await repository.GetPending(20, ct)) {
            using var payload = JsonDocument.Parse(row.PayloadJson);
            var envelope = new KafkaEvent(row.EventId, row.Type, row.Version, row.AggregateId, row.OccurredAt,
                row.CorrelationId, payload.RootElement);
            try {
                await producer.ProduceAsync(TopicFor(row.Type), new Message<string, string> {
                    Key = row.AggregateId.ToString(),
                    Value = JsonSerializer.Serialize(envelope, KafkaEvent.Json)
                }, ct);
            }
            catch (ProduceException<string, string> exception) {
                logger.LogWarning(exception, "Kafka rejected event {EventId} ({EventType}), request {CorrelationId}",
                    row.EventId, row.Type, row.CorrelationId);
                await repository.ScheduleRetry(row.EventId, DateTimeOffset.UtcNow.AddSeconds(2), ct);
                continue;
            }
            await repository.MarkPublished(row.EventId, ct);
        }
    }

    private static string TopicFor(string type) => type switch {
        _ when type.StartsWith("Work", StringComparison.Ordinal) => "teremok.works",
        _ when type.StartsWith("Role", StringComparison.Ordinal) => "teremok.roles",
        _ when type.StartsWith("Render", StringComparison.Ordinal) => "teremok.renders",
        _ when type.StartsWith("User", StringComparison.Ordinal) => "teremok.users",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown event type")
    };
}
