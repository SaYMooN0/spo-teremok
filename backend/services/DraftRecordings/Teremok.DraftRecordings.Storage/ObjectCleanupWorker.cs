using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.operations;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Storage;

internal sealed class ObjectCleanupWorker(
    IServiceScopeFactory scopeFactory, ObjectStorage storage, ILogger<ObjectCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        var queue = new OutageState();
        var objects = new OutageState();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do {
            try {
                await using var scope = scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<IDraftsRepository>();
                var deletions = await repository.ClaimObjectDeletions(20, stoppingToken);
                if (queue.Recovered()) {
                    logger.LogInformation("[{LogKind}] Audio cleanup queue recovered", "infrastructure");
                }
                foreach (var deletion in deletions) {
                    try {
                        await storage.Delete(deletion.Key, stoppingToken);
                        await repository.CompleteObjectDeletion(deletion, stoppingToken);
                        if (objects.Recovered()) {
                            logger.LogInformation("[{LogKind}] Audio object cleanup recovered", "infrastructure");
                        }
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                        if (objects.Failed()) {
                            logger.LogWarning("[{LogKind}] Audio cleanup failed on attempt {Attempt} ({ErrorType})",
                                "infrastructure", deletion.Attempts, ex.GetType().Name);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) {
                if (queue.Failed()) {
                    logger.LogWarning("[{LogKind}] Could not read the audio cleanup queue ({ErrorType})",
                        "infrastructure", ex.GetType().Name);
                }
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
