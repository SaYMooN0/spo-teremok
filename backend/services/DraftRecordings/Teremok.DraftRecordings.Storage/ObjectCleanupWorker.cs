using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.DraftRecordings.Core;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Storage;

internal sealed class ObjectCleanupWorker(
    IServiceScopeFactory scopeFactory, ObjectStorage storage, ILogger<ObjectCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do {
            try {
                await using var scope = scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<IDraftsRepository>();
                var deletions = await repository.ClaimObjectDeletions(20, stoppingToken);
                foreach (var deletion in deletions) {
                    try {
                        await storage.Delete(deletion.Key, stoppingToken);
                        await repository.CompleteObjectDeletion(deletion, stoppingToken);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                        logger.LogWarning(ex, "Audio cleanup attempt {Attempt} failed for {ObjectKey}", deletion.Attempts, deletion.Key);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) {
                logger.LogWarning(ex, "Could not process scheduled audio cleanup");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
