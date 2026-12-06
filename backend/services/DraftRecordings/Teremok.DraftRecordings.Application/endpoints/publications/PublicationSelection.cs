using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.work;

namespace Teremok.DraftRecordings.Application.endpoints.publications;

internal static class PublicationSelection
{
    public static Take[]? OrderByFragment(RoleDetails role, IReadOnlyList<Take> selected, int requestedCount) {
        if (selected.Count != requestedCount || selected.Count != role.FragmentIds.Length ||
            !selected.Select(item => item.FragmentId).ToHashSet().SetEquals(role.FragmentIds)) {
            return null;
        }

        var byFragment = selected.ToDictionary(take => take.FragmentId);
        return role.FragmentIds.Select(fragmentId => byFragment[fragmentId]).ToArray();
    }
}
