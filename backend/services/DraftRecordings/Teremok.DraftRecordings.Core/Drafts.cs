using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Core;

public sealed record AudioFormat
{
    public string Value { get; }
    public string ContentType { get; }

    private AudioFormat(string value, string contentType) {
        Value = value;
        ContentType = contentType;
    }

    public static ErrOr<AudioFormat> Create(string? value) => value switch {
        "mp3" => new AudioFormat("mp3", "audio/mpeg"),
        "wav" => new AudioFormat("wav", "audio/wav"),
        "ogg" => new AudioFormat("ogg", "audio/ogg"),
        _ => new Err("validation.audio_format", ErrCategory.Validation, "format")
    };
}

public sealed record TakeName
{
    public string Value { get; }

    private TakeName(string value) { Value = value; }

    public static ErrOr<TakeName> Create(string? value) {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.EnumerateRunes().Count() > 80 || name.Any(char.IsControl)) {
            return new Err("validation.take_name", ErrCategory.Validation, "name");
        }
        return new TakeName(name);
    }
}

public sealed record Take(
    Guid Id, UserId OwnerId, Guid WorkId, Guid RoleId, Guid FragmentId, TakeName Name,
    string ObjectKey, AudioFormat Format, long DurationMs, long ByteSize, DateTimeOffset CreatedAt);

public enum TakeSort { Date, Duration, Name }
public sealed record TakePage(IReadOnlyList<Take> Items, long Total);

public sealed record PublicationOperation(Guid Id, string Status, string? ErrorCode, string RequestHash);
public sealed record PublicationItem(Guid FragmentId, Guid TakeId, string ObjectKey, long DurationMs, string Format);
public sealed record RolePublication(
    Guid Id, UserId OwnerId, string DisplayName, Guid WorkId, Guid RoleId, bool DeleteSelected,
    string IdempotencyKey, string RequestHash, IReadOnlyList<PublicationItem> Items);

public sealed record ObjectDeletion(string Key, int Attempts);

public interface IDraftsRepository
{
    Task<TakePage> List(UserId owner, Guid roleId, TakeSort sort, bool descending, int limit, int offset, CancellationToken ct);
    Task<Take?> Find(UserId owner, Guid id, CancellationToken ct);
    Task<IReadOnlyList<Take>> FindSelected(UserId owner, Guid workId, Guid roleId, Guid[] ids, CancellationToken ct);
    Task Add(Take take, CancellationToken ct);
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
