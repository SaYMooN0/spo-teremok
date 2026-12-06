using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Core.works;

public interface IWorksRepository
{
    Task<WorkPage<PublicWork>> ListPublic(WorkListQuery query, CancellationToken ct);
    Task<WorkPage<AdminWorkSummary>> ListAdmin(WorkListQuery query, CancellationToken ct);
    Task<PublicWork?> GetPublic(Guid id, CancellationToken ct);
    Task<AdminWork?> GetAdmin(Guid id, CancellationToken ct);
    Task<AdminWork> Create(WorkInput input, CancellationToken ct);
    Task<ErrOr<AdminWork>> Update(Guid id, WorkInput input, CancellationToken ct);
    Task<ErrOrNothing> Delete(Guid id, CancellationToken ct);
    Task<ErrOr<WorkImportResult>> Import(WorkImportInput input, CancellationToken ct);
    Task<ErrOr<AdminWork>> Publish(AdminWork validatedWork, string correlationId, CancellationToken ct);
    Task MarkReady(Guid workId, Guid eventId, CancellationToken ct);
    Task<long> CountPublished(CancellationToken ct);
}
