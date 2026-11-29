using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Teremok.Recordings.Core;
using Teremok.SharedStorage;

namespace Teremok.Recordings.Storage;

internal sealed class ObjectCleanupWorker(IServiceScopeFactory scopes, ObjectStorage storage,
    ILogger<ObjectCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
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
                        }
                        catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                            logger.LogWarning(error, "Could not delete unused render object {Key}", key);
                        }
                        await repository.FinishObjectDeletion(key, deleted, stoppingToken);
                    }
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                    logger.LogWarning(error, "Could not process render object deletions");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
