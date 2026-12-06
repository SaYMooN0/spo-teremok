namespace Teremok.Recordings.Core;

public sealed record RolePublication(Guid PublicationId, Guid OwnerId, string DisplayName, Guid WorkId,
    Guid RoleId, PublicationItem[] Items);

public sealed record PublicationItem(Guid FragmentId, string ObjectKey, long DurationMs, string Format);

public sealed record PublicationSummary(Guid Id, Guid WorkId, Guid RoleId, string DisplayName, DateTimeOffset CreatedAt);
