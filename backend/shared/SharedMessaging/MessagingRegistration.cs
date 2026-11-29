using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.SharedCore.messaging;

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
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig {
            BootstrapServers = brokers,
            GroupId = group,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            MaxPollIntervalMs = 600000,
            MaxPartitionFetchBytes = 8388608
        }).Build();
        consumer.Subscribe(topics);
        try {
            while (!stoppingToken.IsCancellationRequested) {
                ConsumeResult<string, string>? received;
                try { received = consumer.Consume(TimeSpan.FromSeconds(1)); }
                catch (ConsumeException exception) when (!exception.Error.IsFatal) {
                    logger.LogWarning(exception, "Kafka consumer {Group} could not fetch messages", group);
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }
                if (received is null) { continue; }
                try {
                    var envelope = JsonSerializer.Deserialize<KafkaEvent>(received.Message.Value, KafkaEvent.Json)
                        ?? throw new JsonException("Empty Kafka event");
                    if (envelope.Version != 1 || envelope.EventId == Guid.Empty) {
                        throw new JsonException("Invalid Kafka event envelope");
                    }
                    using var log = logger.BeginScope("Kafka {EventId}, request {CorrelationId}",
                        envelope.EventId, envelope.CorrelationId);
                    await using var scope = scopes.CreateAsyncScope();
                    await handler(scope.ServiceProvider, envelope, stoppingToken);
                    consumer.Commit(received);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested) {
                    logger.LogWarning(exception, "Kafka consumer {Group} will retry {Offset}", group, received.TopicPartitionOffset);
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    if (consumer.Assignment.Contains(received.TopicPartition)) { consumer.Seek(received.TopicPartitionOffset); }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { consumer.Close(); }
    }
}
