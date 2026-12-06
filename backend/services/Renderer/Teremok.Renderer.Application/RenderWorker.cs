using System.Diagnostics;
using Teremok.SharedCore.operations;
using Teremok.Renderer.Core;

namespace Teremok.Renderer.Application;

internal sealed class RenderWorker(RecordingsClient recordings, IAudioRenderer renderer, RenderWakeup wakeup,
    ILogger<RenderWorker> logger) : BackgroundService
{
    private readonly OutageState _claims = new();

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(1, RenderWakeup.WorkerCount).Select(index => Work(index, stoppingToken)));

    private async Task Work(int index, CancellationToken stoppingToken) {
        try {
            while (!stoppingToken.IsCancellationRequested) {
                ClaimedRender? job = null;
                try {
                    job = await recordings.Claim(stoppingToken);
                    if (_claims.Recovered()) {
                        logger.LogInformation("[{LogKind}] Renderer can reach the render queue again", "infrastructure");
                    }
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                    if (_claims.Failed()) {
                        logger.LogWarning("[{LogKind}] Renderer worker {Worker} could not access the render queue ({ErrorType})",
                            "infrastructure", index, error.GetType().Name);
                    }
                }
                if (job is not null) {
                    logger.LogInformation("[{LogKind}] Renderer worker {Worker} processing {RenderId}",
                        "infrastructure", index, job.Id);
                    try { await Process(job, stoppingToken); }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested) {
                        logger.LogError("[{LogKind}] Renderer stopped processing {RenderId} ({ErrorType})",
                            "infrastructure", job.Id, error.GetType().Name);
                    }
                    continue;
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
                        logger.LogWarning("[{LogKind}] Render lease no longer active for {RenderId}",
                            "infrastructure", job.Id);
                        await jobLifetime.CancelAsync();
                        return;
                    }
                    renewedAt = Stopwatch.GetTimestamp();
                }
                catch (Exception error) when (!ct.IsCancellationRequested) {
                    if (Stopwatch.GetElapsedTime(renewedAt) >= TimeSpan.FromSeconds(36)) {
                        logger.LogError("[{LogKind}] Render stopped after lease renewal failed for {RenderId} ({ErrorType})",
                            "infrastructure", job.Id, error.GetType().Name);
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
                    logger.LogWarning("[{LogKind}] Render outcome was rejected for inactive lease on {RenderId}",
                        "infrastructure", job.Id);
                }
                return;
            }
            catch (Exception error) when (!ct.IsCancellationRequested) {
                if (attempt == 3) {
                    logger.LogError("[{LogKind}] Could not report render outcome for {RenderId} after {Attempt} attempts ({ErrorType})",
                        "infrastructure", job.Id, attempt, error.GetType().Name);
                }
                else {
                    await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
                }
            }
        }
        // If the outcome could not be reported, lease expiration makes the job eligible for recovery.
    }
}
