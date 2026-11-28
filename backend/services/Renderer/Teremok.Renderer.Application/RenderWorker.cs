namespace Teremok.Renderer.Application;

internal sealed class RenderWorker(ILogger<RenderWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) {
        // TODO: four worker loops, Recordings internal claim/heartbeat/complete/fail API.
        // Durable queue + lease belong to Recordings DB; Kafka is a wake-up notification.
        // Completion -> Recordings transaction + outbox, never direct Kafka produce here.
        logger.LogWarning("Renderer is a reference scaffold; processing is not implemented");
        return Task.CompletedTask;
    }
}
