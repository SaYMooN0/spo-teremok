using Teremok.DraftRecordings.Core;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

internal sealed record TakeResponse(
    Guid Id, Guid FragmentId, string Name, DateTimeOffset CreatedAt, long DurationMs, string Format)
{
    public static TakeResponse From(Take take) =>
        new(take.Id, take.FragmentId, take.Name.Value, take.CreatedAt, take.DurationMs, take.Format.Value);
}
