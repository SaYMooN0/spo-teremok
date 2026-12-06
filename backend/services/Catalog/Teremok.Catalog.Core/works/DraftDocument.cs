using Teremok.SharedCore.work;

namespace Teremok.Catalog.Core.works;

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
