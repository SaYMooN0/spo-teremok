using Teremok.SharedCore.work;

namespace Teremok.Catalog.Core.works;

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

public record AdminWorkSummary(Guid Id, string? ImportKey, string Title, string Author, string Description,
    string Status, bool ContentReady, DateTimeOffset? PublishedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
