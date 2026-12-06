using Teremok.Recordings.Core;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Recordings.Database;

internal sealed record PublicationSelection(Guid Id, Guid RoleId);
internal sealed record PublicationAudio(Guid PublicationId, Guid FragmentId, string ObjectKey);

internal sealed record RenderAssembly(Dictionary<Guid, Guid> Selections, ManifestPart[] Manifest)
{
    public static ErrOr<RenderAssembly> Build(RenderCreation creation, PublishedContent content,
        IReadOnlyList<PublicationSelection> rows, IEnumerable<PublicationAudio> items) {
        if (rows.Count != creation.PublicationIds.Length ||
            !rows.Select(row => row.RoleId).Order().SequenceEqual(content.Roles.Select(role => role.Id).Order())) {
            return new Err("recordings.invalid_selections", ErrCategory.Conflict);
        }

        var selections = rows.ToDictionary(row => row.RoleId, row => row.Id);
        var keys = items.ToDictionary(item => (item.PublicationId, item.FragmentId), item => item.ObjectKey);
        var parts = new List<ManifestPart>();
        foreach (var segment in content.Segments) {
            var inputKeys = new List<string>();
            foreach (var fragment in segment.Fragments) {
                if (!selections.TryGetValue(fragment.RoleId, out var publicationId) ||
                    !keys.TryGetValue((publicationId, fragment.Id), out var key)) {
                    return IncompletePublication();
                }
                inputKeys.Add(key);
            }
            if (inputKeys.Count == 0) {
                return IncompletePublication();
            }
            parts.Add(new ManifestPart(segment.Id, inputKeys.ToArray()));
        }
        if (parts.Count == 0 || parts.Sum(part => part.InputKeys.Length) != keys.Count) {
            return IncompletePublication();
        }

        ManifestPart[] manifest = creation.SplitBySegment ? parts.ToArray() :
            [new ManifestPart(null, parts.SelectMany(part => part.InputKeys).ToArray())];
        return new RenderAssembly(selections, manifest);
    }

    private static Err IncompletePublication() => new("recordings.incomplete_publication", ErrCategory.Conflict);
}
