using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Core;

public sealed record RolePublication(
    Guid Id, UserId OwnerId, string DisplayName, Guid WorkId, Guid RoleId, bool DeleteSelected,
    string IdempotencyKey, string RequestHash, IReadOnlyList<PublicationItem> Items);

public sealed record PublicationItem(Guid FragmentId, Guid TakeId, string ObjectKey, long DurationMs, string Format);

public sealed record PublicationOperation(Guid Id, string Status, string? ErrorCode, string RequestHash);
