using System.Diagnostics;
using Teremok.Renderer.Core;

namespace Teremok.Renderer.Application;

internal sealed class RenderWorker(RecordingsClient recordings, IAudioRenderer renderer, RenderWakeup wakeup,
    ILogger<RenderWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(1, RenderWakeup.WorkerCount).Select(index => Work(index, stoppingToken)));

    private async Task Work(int index, CancellationToken stoppingToken) {
        try {
            while (!stoppingToken.IsCancellationRequested) {
                try {
                    var job = await recordings.Claim(stoppingToken);
                    if (job is not null) {
                        using var scope = logger.BeginScope("Render {RenderId}, worker {Worker}", job.Id, index);
                        await Process(job, stoppingToken);
                        continue;
                    }
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                    logger.LogWarning(error, "Renderer worker {Worker} could not process a job", index);
                }
                await wakeup.Wait(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task Process(ClaimedRender job, CancellationToken stoppingToken) {
        using var jobLifetime = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        using var heartbeatLifetime = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var heartbeat = RenewLease(job, jobLifetime, heartbeatLifetime.Token);
        try {
            RenderedOutput[] outputs;
            try {
                outputs = await renderer.Render(job, jobLifetime.Token);
            }
            catch (Exception error) when (!jobLifetime.IsCancellationRequested) {
                logger.LogWarning(error, "Audio processing failed for {RenderId}", job.Id);
                var failure = error as RenderException;
                await Report(job, ct => recordings.Fail(job, failure?.Code ?? "recordings.render_unavailable",
                    failure?.Transient ?? true, ct), jobLifetime.Token);
                return;
            }

            await Report(job, ct => recordings.Complete(job, outputs, ct), jobLifetime.Token);
        }
        catch (OperationCanceledException) when (jobLifetime.IsCancellationRequested) { }
        finally {
            await heartbeatLifetime.CancelAsync();
            await heartbeat;
        }
    }

    private async Task RenewLease(ClaimedRender job, CancellationTokenSource jobLifetime, CancellationToken ct) {
        var renewedAt = Stopwatch.GetTimestamp();
        try {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(12));
            while (await timer.WaitForNextTickAsync(ct)) {
                try {
                    if (!await recordings.Heartbeat(job, ct)) {
                        await jobLifetime.CancelAsync();
                        return;
                    }
                    renewedAt = Stopwatch.GetTimestamp();
                }
                catch (Exception error) when (!ct.IsCancellationRequested) {
                    logger.LogWarning(error, "Could not renew render lease for {RenderId}", job.Id);
                    if (Stopwatch.GetElapsedTime(renewedAt) >= TimeSpan.FromSeconds(36)) {
                        await jobLifetime.CancelAsync();
                        return;
                    }
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task Report(ClaimedRender job, Func<CancellationToken, Task<bool>> report, CancellationToken ct) {
        for (var attempt = 1; attempt <= 3; attempt++) {
            try {
                if (!await report(ct)) {
                    logger.LogInformation("Recordings no longer owns the submitted lease for {RenderId}", job.Id);
                }
                return;
            }
            catch (Exception error) when (!ct.IsCancellationRequested) {
                logger.LogWarning(error, "Could not report render {RenderId} on attempt {Attempt}", job.Id, attempt);
                if (attempt < 3) {
                    await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
                }
            }
        }
        // If the outcome could not be reported, lease expiration makes the job eligible for recovery.
    }
}
