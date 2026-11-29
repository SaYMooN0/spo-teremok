using Teremok.SharedCore.work;

namespace Teremok.TextWorkContent.Core.works;

public interface IContentRepository
{
    Task<PublishedContent?> GetWork(Guid workId, CancellationToken ct);
    Task<RoleDetails?> GetRole(Guid id, CancellationToken ct);
    Task<FragmentDetails?> GetFragment(Guid id, CancellationToken ct);
    Task<long> CountWorks(CancellationToken ct);
    Task Save(PublishedContent content, Guid eventId, string correlationId, CancellationToken ct);
}
