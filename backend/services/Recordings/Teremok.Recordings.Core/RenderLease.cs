namespace Teremok.Recordings.Core;

public sealed record RenderClaim(Guid Id, Guid LeaseToken, string Format, ClaimedPart[] Parts);

public sealed record ClaimedPart(int Index, Guid? SegmentId, string[] InputKeys, string ObjectKey);

public sealed record OutputMetadata(int Index, long DurationMs, long ByteSize);

public enum LeaseResult { Applied, Lost, InvalidOutputs }
