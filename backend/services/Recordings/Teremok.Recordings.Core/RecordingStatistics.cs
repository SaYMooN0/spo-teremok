namespace Teremok.Recordings.Core;

public sealed record RecordingStatistics(long PublishedRoles, long Renders, long Queued, long Running, long Failed);
