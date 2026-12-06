using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.SharedCore.messaging;
using Teremok.SharedCore.operations;

namespace Teremok.SharedMessaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddOutboxDispatcher(this IServiceCollection services, IConfiguration configuration) {
        var brokers = Brokers(configuration);
        return services.AddHostedService(provider => new OutboxDispatcher(brokers,
            provider.GetRequiredService<IOutboxRepository>(), provider.GetRequiredService<ILogger<OutboxDispatcher>>()));
    }

    public static IServiceCollection AddKafkaConsumer(this IServiceCollection services, IConfiguration configuration,
        string group, string[] topics, Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handler) {
        var brokers = Brokers(configuration);
        return services.AddSingleton<IHostedService>(provider => new KafkaConsumer(brokers, group, topics, handler,
            provider.GetRequiredService<IServiceScopeFactory>(), provider.GetRequiredService<ILogger<KafkaConsumer>>()));
    }

    private static string Brokers(IConfiguration configuration) =>
        configuration["Kafka:BootstrapServers"] is { Length: > 0 } brokers ? brokers :
            throw new InvalidOperationException("Configure Kafka:BootstrapServers.");
}

internal sealed class KafkaConsumer(string brokers, string group, string[] topics,
    Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handler,
    IServiceScopeFactory scopes, ILogger<KafkaConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        await Task.Yield();
        var fetch = new OutageState();
        var retries = new Dictionary<TopicPartition, Offset>();
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig {
            BootstrapServers = brokers,
            GroupId = group,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            MaxPollIntervalMs = 600000,
            MaxPartitionFetchBytes = 8388608
        }).SetLogHandler((_, _) => { })
            .SetErrorHandler((_, error) => {
                if (fetch.Failed()) {
                    logger.LogWarning("[{LogKind}] Kafka consumer {Group} unavailable ({KafkaError})",
                        "infrastructure", group, error.Code);
                }
            }).Build();
        consumer.Subscribe(topics);
        try {
            while (!stoppingToken.IsCancellationRequested) {
                ConsumeResult<string, string>? received;
                try { received = consumer.Consume(TimeSpan.FromSeconds(1)); }
                catch (ConsumeException exception) when (!exception.Error.IsFatal) {
                    if (fetch.Failed()) {
                        logger.LogWarning("[{LogKind}] Kafka consumer {Group} could not fetch messages ({KafkaError})",
                            "infrastructure", group, exception.Error.Code);
                    }
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }
                if (received is null) { continue; }
                if (fetch.Recovered()) {
                    logger.LogInformation("[{LogKind}] Kafka consumer {Group} received messages again",
                        "infrastructure", group);
                }
                KafkaEvent? envelope = null;
                try {
                    envelope = JsonSerializer.Deserialize<KafkaEvent>(received.Message.Value, KafkaEvent.Json)
                        ?? throw new JsonException("Empty Kafka event");
                    if (envelope.Version != 1 || envelope.EventId == Guid.Empty) {
                        throw new JsonException("Invalid Kafka event envelope");
                    }
                    await using var scope = scopes.CreateAsyncScope();
                    await handler(scope.ServiceProvider, envelope, stoppingToken);
                    consumer.Commit(received);
                    if (retries.Remove(received.TopicPartition, out var lastRetry) && lastRetry == received.Offset) {
                        logger.LogInformation("[{LogKind}] Kafka consumer {Group} handled {Offset} after retry",
                            "infrastructure", group, received.TopicPartitionOffset);
                    }
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested) {
                    if (!retries.TryGetValue(received.TopicPartition, out var lastRetry) || lastRetry != received.Offset) {
                        retries[received.TopicPartition] = received.Offset;
                        logger.LogError(
                            "[{LogKind}] Kafka consumer {Group} will retry {Topic}/{Partition}/{Offset}, event {EventId}, request {CorrelationId}, error {ErrorType}",
                            "error", group, received.Topic, received.Partition.Value, received.Offset.Value,
                            envelope?.EventId, envelope?.CorrelationId, exception.GetType().Name);
                    }
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    if (consumer.Assignment.Contains(received.TopicPartition)) { consumer.Seek(received.TopicPartitionOffset); }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (KafkaException exception) {
            logger.LogCritical("[{LogKind}] Kafka consumer {Group} stopped ({KafkaError})",
                "infrastructure", group, exception.Error.Code);
            throw new InvalidOperationException("Kafka consumer stopped.");
        }
        finally { consumer.Close(); }
    }
}
