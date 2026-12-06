namespace Teremok.SharedCore.work;

public sealed record PublishedContent(
    Guid WorkId, string Title, DateTimeOffset PublishedAt, ContentRole[] Roles, ContentSegment[] Segments);

public sealed record ContentRole(Guid Id, string Name);
public sealed record ContentSegment(Guid Id, string Title, ContentFragment[] Fragments);
public sealed record ContentFragment(Guid Id, Guid RoleId, string Text, int WordCount);
public sealed record RoleDetails(Guid Id, Guid WorkId, string Name, Guid[] FragmentIds);
public sealed record FragmentDetails(Guid Id, Guid WorkId, Guid SegmentId, Guid RoleId, string Text, int WordCount);
public sealed record WorkContentReady(Guid WorkId);
