namespace Teremok.Recordings.Core;

public sealed record RenderCreation(Guid WorkId, Guid[] PublicationIds, string Format, bool SplitBySegment);

public sealed record CreationResult(Guid? Id, string? ErrorCode);
