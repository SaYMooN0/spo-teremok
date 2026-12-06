using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.Recordings.Core;
using Teremok.SharedCore.operations;
using Teremok.SharedStorage;

namespace Teremok.Recordings.Storage;

internal sealed class ObjectCleanupWorker(IServiceScopeFactory scopes, ObjectStorage storage,
    ILogger<ObjectCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        var queue = new OutageState();
        var objects = new OutageState();
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try {
            do {
                try {
                    await using var scope = scopes.CreateAsyncScope();
                    var repository = scope.ServiceProvider.GetRequiredService<IRecordingsRepository>();
                    foreach (var key in await repository.GetObjectDeletions(stoppingToken)) {
                        var deleted = false;
                        try {
                            await storage.Delete(key, stoppingToken);
                            deleted = true;
                            if (objects.Recovered()) {
                                logger.LogInformation("[{LogKind}] Render object deletion recovered", "infrastructure");
                            }
                        }
                        catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                            if (objects.Failed()) {
                                logger.LogWarning("[{LogKind}] Render object deletion failed ({ErrorType})",
                                    "infrastructure", error.GetType().Name);
                            }
                        }
                        await repository.FinishObjectDeletion(key, deleted, stoppingToken);
                    }
                    if (queue.Recovered()) {
                        logger.LogInformation("[{LogKind}] Render cleanup queue recovered", "infrastructure");
                    }
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                    if (queue.Failed()) {
                        logger.LogWarning("[{LogKind}] Could not process the render cleanup queue ({ErrorType})",
                            "infrastructure", error.GetType().Name);
                    }
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
