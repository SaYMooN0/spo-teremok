using Teremok.SharedCore.work;

namespace Teremok.Recordings.Core;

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
