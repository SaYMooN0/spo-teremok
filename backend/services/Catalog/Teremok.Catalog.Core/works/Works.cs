using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Core.works;

public sealed record PublicWork(Guid Id, string Title, string Author, string Description, DateTimeOffset PublishedAt);

public record AdminWorkSummary(Guid Id, string? ImportKey, string Title, string Author, string Description,
    string Status, bool ContentReady, DateTimeOffset? PublishedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record AdminWork(Guid Id, string? ImportKey, string Title, string Author, string Description,
    string Status, bool ContentReady, DateTimeOffset? PublishedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DraftDocument Document)
    : AdminWorkSummary(Id, ImportKey, Title, Author, Description, Status, ContentReady, PublishedAt, CreatedAt, UpdatedAt)
{
    public WorkDocumentRequest ToRequest() => new(Title, Author, Description,
        Document.Roles.Select(role => new RoleRequest(role.Key, role.Name)).ToArray(),
        Document.Segments.Select(segment => new SegmentRequest(segment.Key, segment.Title,
            segment.Fragments.Select(fragment => new FragmentRequest(fragment.Key, fragment.RoleKey, fragment.Text))
                .ToArray())).ToArray());

    public PublishedContent Snapshot(DateTimeOffset publishedAt) => new(Id, Title, publishedAt,
        Document.Roles.Select(role => new ContentRole(role.Id, role.Name)).ToArray(),
        Document.Segments.Select(segment => new ContentSegment(segment.Id, segment.Title,
            segment.Fragments.Select(fragment =>
                new ContentFragment(fragment.Id, fragment.RoleId, fragment.Text, fragment.WordCount)).ToArray()))
            .ToArray());
}

public sealed record DraftDocument(DraftRole[] Roles, DraftSegment[] Segments)
{
    public static DraftDocument FromInput(WorkInput input, DraftDocument? existing = null) {
        var roleIds = existing?.Roles.ToDictionary(role => role.Key, role => role.Id);
        var segmentIds = existing?.Segments.ToDictionary(segment => segment.Key, segment => segment.Id);
        var fragmentIds = existing?.Segments.SelectMany(segment => segment.Fragments)
            .ToDictionary(fragment => fragment.Key, fragment => fragment.Id);

        var roles = input.Roles.Select(role => new DraftRole(
            ExistingId(roleIds, role.Key), role.Key, role.Name)).ToArray();
        var newRoleIds = roles.ToDictionary(role => role.Key, role => role.Id);

        var segments = input.Segments.Select(segment => new DraftSegment(
            ExistingId(segmentIds, segment.Key),
            segment.Key, segment.Title, segment.Fragments.Select(fragment => new DraftFragment(
                ExistingId(fragmentIds, fragment.Key), fragment.Key, fragment.RoleKey,
                newRoleIds[fragment.RoleKey], fragment.Text, fragment.WordCount)).ToArray())).ToArray();
        return new DraftDocument(roles, segments);
    }

    private static Guid ExistingId(Dictionary<string, Guid>? ids, string key) =>
        ids is not null && ids.TryGetValue(key, out var id) ? id : Guid.NewGuid();
}

public sealed record DraftRole(Guid Id, string Key, string Name);
public sealed record DraftSegment(Guid Id, string Key, string Title, DraftFragment[] Fragments);
public sealed record DraftFragment(Guid Id, string Key, string RoleKey, Guid RoleId, string Text, int WordCount);

public sealed record WorkPage<T>(IReadOnlyList<T> Items, long Total, int Limit, int Offset);
public sealed record WorkListQuery(string Search, string Sort, bool Descending, int Limit, int Offset);
public sealed record WorkImportResult(AdminWork Work, bool Changed);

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

public static class WorkErrors
{
    public static Err NotFound => new("work.not_found", ErrCategory.NotFound);
    public static Err Immutable => new("work.published_immutable", ErrCategory.Conflict);
    public static Err Changed => new("work.changed", ErrCategory.Conflict);
}
