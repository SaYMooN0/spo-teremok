using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Core;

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
