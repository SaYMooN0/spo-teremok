namespace Teremok.Recordings.Core;

public sealed record RenderJob(Guid Id, Guid OwnerId, Guid WorkId, string DisplayName, string Status, string Format,
    bool SplitBySegment, string? ErrorCode, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, RenderOutput[] Outputs);

public sealed record RenderOutput(int Index, Guid? SegmentId, string ObjectKey, string Format, long DurationMs, long ByteSize);
