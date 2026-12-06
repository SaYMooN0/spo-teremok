using Teremok.SharedCore.audio;
using Teremok.SharedCore.errs;

namespace Teremok.SharedCore.work;

public sealed record WorkDocumentRequest(
    string? Title, string? Author, string? Description, RoleRequest?[]? Roles, SegmentRequest?[]? Segments)
{
    public ErrOr<WorkInput> Validate(bool complete = false) {
        var errors = new WorkValidationErrors();
        var title = errors.Text(Title, "title", 200);
        var author = errors.Text(Author, "author", 200);
        var description = errors.Text(Description, "description", 4000, required: false);
        var roles = new List<RoleInput>();
        var segments = new List<SegmentInput>();
        var roleKeys = new HashSet<string>(StringComparer.Ordinal);
        var segmentKeys = new HashSet<string>(StringComparer.Ordinal);
        var fragmentKeys = new HashSet<string>(StringComparer.Ordinal);
        var usedRoles = new HashSet<string>(StringComparer.Ordinal);

        if (complete && Roles is not { Length: > 0 }) { errors.Required("roles"); }
        if (complete && Segments is not { Length: > 0 }) { errors.Required("segments"); }

        for (var index = 0; index < (Roles?.Length ?? 0); index++) {
            var role = Roles![index];
            var field = $"roles[{index}]";
            if (role is null) {
                errors.Required(field);
                continue;
            }
            var key = errors.Key(role.Key, $"{field}.key", roleKeys);
            var name = errors.Text(role.Name, $"{field}.name", 160);
            roles.Add(new RoleInput(key, name));
        }

        for (var index = 0; index < (Segments?.Length ?? 0); index++) {
            var segment = Segments![index];
            var field = $"segments[{index}]";
            if (segment is null) {
                errors.Required(field);
                continue;
            }
            var key = errors.Key(segment.Key, $"{field}.key", segmentKeys);
            var segmentTitle = errors.Text(segment.Title, $"{field}.title", 200);
            var fragments = new List<FragmentInput>();
            if (complete && segment.Fragments is not { Length: > 0 }) { errors.Required($"{field}.fragments"); }
            for (var fragmentIndex = 0; fragmentIndex < (segment.Fragments?.Length ?? 0); fragmentIndex++) {
                var fragment = segment.Fragments![fragmentIndex];
                var fragmentField = $"{field}.fragments[{fragmentIndex}]";
                if (fragment is null) {
                    errors.Required(fragmentField);
                    continue;
                }
                var fragmentKey = errors.Key(fragment.Key, $"{fragmentField}.key", fragmentKeys);
                var roleKey = errors.Text(fragment.RoleKey, $"{fragmentField}.roleKey", 128);
                if (roleKey.Length > 0 && !roleKeys.Contains(roleKey)) {
                    errors.Add("content.unknown_role", $"{fragmentField}.roleKey");
                }
                usedRoles.Add(roleKey);
                var text = errors.Text(fragment.Text, $"{fragmentField}.text", int.MaxValue);
                var wordCount = WorkWords.Count(text);
                if (wordCount == 0 && text.Length > 0) {
                    errors.Required($"{fragmentField}.text");
                }
                else if (complete && wordCount > 0 &&
                    RecordingDuration.ForWordCount(wordCount).IsErr(out var durationError)) {
                    errors.Add(durationError.Code, $"{fragmentField}.text");
                }
                fragments.Add(new FragmentInput(fragmentKey, roleKey, text, wordCount));
            }
            segments.Add(new SegmentInput(key, segmentTitle, fragments.ToArray()));
        }

        if (complete) {
            for (var index = 0; index < (Roles?.Length ?? 0); index++) {
                var key = Roles![index]?.Key?.Trim();
                if (!string.IsNullOrEmpty(key) && !usedRoles.Contains(key)) {
                    errors.Add("content.unused_role", $"roles[{index}].key");
                }
            }
        }

        return errors.ToErr() is { } err
            ? err
            : new WorkInput(title, author, description, roles.ToArray(), segments.ToArray());
    }
}

public sealed record RoleRequest(string? Key, string? Name);

public sealed record SegmentRequest(string? Key, string? Title, FragmentRequest?[]? Fragments);

public sealed record FragmentRequest(string? Key, string? RoleKey, string? Text);
