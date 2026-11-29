using Teremok.SharedCore.work;

namespace Teremok.Recordings.Core;

public sealed record PublicationItem(Guid FragmentId, string ObjectKey, long DurationMs, string Format);
public sealed record RolePublication(Guid PublicationId, Guid OwnerId, string DisplayName, Guid WorkId,
    Guid RoleId, PublicationItem[] Items);
public sealed record DisplayNameChanged(Guid UserId, string DisplayName);
public sealed record PublicationSummary(Guid Id, Guid WorkId, Guid RoleId, string DisplayName, DateTimeOffset CreatedAt);

public sealed record RenderCreation(Guid WorkId, Guid[] PublicationIds, string Format, bool SplitBySegment);
public sealed record ManifestPart(Guid? SegmentId, string[] InputKeys);
public sealed record ClaimedPart(int Index, Guid? SegmentId, string[] InputKeys, string ObjectKey);
public sealed record RenderClaim(Guid Id, Guid LeaseToken, string Format, ClaimedPart[] Parts);
public sealed record OutputMetadata(int Index, long DurationMs, long ByteSize);
public sealed record RenderOutput(int Index, Guid? SegmentId, string ObjectKey, string Format, long DurationMs, long ByteSize);
public sealed record RenderJob(Guid Id, Guid OwnerId, Guid WorkId, string DisplayName, string Status, string Format,
    bool SplitBySegment, string? ErrorCode, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, RenderOutput[] Outputs);
public sealed record RecordingStatistics(long PublishedRoles, long Renders, long Queued, long Running, long Failed);

public sealed record PageRequest(int Limit, long Offset, string Sort, bool Ascending);
public sealed record Page<T>(IReadOnlyList<T> Items, long Total);
public sealed record CreationResult(Guid? Id, string? ErrorCode);

public static class RecordingFormats
{
    public static bool IsSupported(string? format) => format is "mp3" or "wav" or "ogg";

    public static string ContentType(string format) => format switch {
        "mp3" => "audio/mpeg",
        "wav" => "audio/wav",
        "ogg" => "audio/ogg",
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };
}

public interface IRecordingsRepository
{
    Task PublishRole(RolePublication publication, Guid eventId, string correlationId, CancellationToken ct);
    Task UpdateDisplayName(DisplayNameChanged change, Guid eventId, DateTimeOffset occurredAt, CancellationToken ct);
    Task<Page<PublicationSummary>> ListPublications(Guid workId, Guid? roleId, PageRequest page, CancellationToken ct);
    Task<CreationResult?> FindCreation(Guid ownerId, string idempotencyKey, string requestHash, CancellationToken ct);
    Task<CreationResult> CreateRender(Guid ownerId, string displayName, string idempotencyKey, string requestHash,
        RenderCreation creation, PublishedContent content, string correlationId, CancellationToken ct);
    Task<RenderJob?> GetRender(Guid id, bool showPrivate, Guid? ownerId, CancellationToken ct);
    Task<Page<RenderJob>> ListRenders(Guid? workId, Guid? ownerId, PageRequest page, CancellationToken ct);
    Task<RenderOutput?> GetOutput(Guid id, int index, CancellationToken ct);
    Task<RenderClaim?> Claim(CancellationToken ct);
    Task<bool> Heartbeat(Guid id, Guid leaseToken, CancellationToken ct);
    Task<LeaseResult> Complete(Guid id, Guid leaseToken, OutputMetadata[] outputs, CancellationToken ct);
    Task<LeaseResult> Fail(Guid id, Guid leaseToken, bool transient, string errorCode, CancellationToken ct);
    Task<RecordingStatistics> GetStatistics(CancellationToken ct);
    Task<IReadOnlyList<string>> GetObjectDeletions(CancellationToken ct);
    Task FinishObjectDeletion(string objectKey, bool succeeded, CancellationToken ct);
}

public enum LeaseResult { Applied, Lost, InvalidOutputs }
