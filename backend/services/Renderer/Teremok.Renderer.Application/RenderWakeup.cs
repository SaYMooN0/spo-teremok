using System.Threading.Channels;

namespace Teremok.Renderer.Application;

internal sealed class RenderWakeup
{
    public const int WorkerCount = 4;
    private readonly Channel<byte> _signals = Channel.CreateBounded<byte>(new BoundedChannelOptions(WorkerCount) {
        FullMode = BoundedChannelFullMode.DropWrite
    });

    public void Notify() {
        // Waking is idempotent. Ownership is established by the database claim.
        for (var index = 0; index < WorkerCount; index++) {
            _signals.Writer.TryWrite(0);
        }
    }

    public async Task Wait(CancellationToken stoppingToken) {
        using var poll = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        poll.CancelAfter(TimeSpan.FromSeconds(3));
        try {
            await _signals.Reader.ReadAsync(poll.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested) { }
    }
}
