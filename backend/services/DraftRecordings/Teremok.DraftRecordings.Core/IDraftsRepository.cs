using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Core;

public interface IDraftsRepository
{
    Task<TakePage> List(
        UserId owner, Guid roleId, Guid? fragmentId, TakeSort sort, bool descending, int limit, int offset, CancellationToken ct);
    Task<Take?> Find(UserId owner, Guid id, CancellationToken ct);
    Task<IReadOnlyList<Take>> FindSelected(UserId owner, Guid workId, Guid roleId, Guid[] ids, CancellationToken ct);
    Task Add(Take take, CancellationToken ct);
    Task<bool> Select(UserId owner, Guid id, CancellationToken ct);
    Task Deselect(UserId owner, Guid id, CancellationToken ct);
    Task<Take?> Rename(UserId owner, Guid id, TakeName name, CancellationToken ct);
    Task<bool> Delete(UserId owner, Guid id, CancellationToken ct);
    Task<long> Count(CancellationToken ct);

    Task<PublicationOperation?> FindOperation(UserId owner, Guid id, CancellationToken ct);
    Task<PublicationOperation?> FindOperation(UserId owner, string idempotencyKey, CancellationToken ct);
    Task<PublicationOperation?> AddPublication(RolePublication publication, string correlationId, CancellationToken ct);
    Task CompletePublication(Guid eventId, Guid publicationId, CancellationToken ct);

    Task TrackObjects(string[] keys, CancellationToken ct);
    Task<IReadOnlyList<ObjectDeletion>> ClaimObjectDeletions(int limit, CancellationToken ct);
    Task CompleteObjectDeletion(ObjectDeletion deletion, CancellationToken ct);
}
