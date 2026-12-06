using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Core;

public sealed record Take(
    Guid Id, UserId OwnerId, Guid WorkId, Guid RoleId, Guid FragmentId, TakeName Name,
    string ObjectKey, AudioFormat Format, long DurationMs, long ByteSize, DateTimeOffset CreatedAt);

public enum TakeSort { Date, Duration, Name }

public sealed record TakePage(IReadOnlyList<Take> Items, long Total);
