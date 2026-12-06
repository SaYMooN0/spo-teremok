namespace Teremok.Renderer.Core;

public sealed record ClaimedRender(Guid Id, Guid LeaseToken, string Format, RenderPart[] Parts);
public sealed record RenderPart(int Index, Guid? SegmentId, string[] InputKeys, string ObjectKey);
public sealed record RenderedOutput(int Index, long DurationMs, long ByteSize);

public interface IAudioRenderer
{
    Task<RenderedOutput[]> Render(ClaimedRender job, CancellationToken ct);
}

public sealed class RenderException(string code, bool transient, Exception? inner = null)
    : Exception(code, inner)
{
    public string Code { get; } = code;
    public bool Transient { get; } = transient;
}
