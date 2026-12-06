using Teremok.SharedCore.errs;

namespace Teremok.SharedCore.work;

internal sealed class WorkValidationErrors
{
    private readonly List<Err> _errors = [];

    public void Add(Err error) => _errors.Add(error);
    public void Add(string code, string field) => Add(new Err(code, ErrCategory.Validation, field));
    public void Required(string field) => Add("validation.required", field);

    public string Text(string? value, string field, int max, bool required = true) {
        var text = value?.Trim() ?? string.Empty;
        if (required && text.Length == 0) {
            Required(field);
        }
        else if (text.Length > max) {
            Add(new Err("validation.length", ErrCategory.Validation, field,
                new Dictionary<string, object?> { ["min"] = required ? 1 : 0, ["max"] = max }));
        }
        else if (text.Contains('\0')) {
            Add("validation.invalid", field);
        }
        return text;
    }

    public string Key(string? value, string field, HashSet<string> keys) {
        var key = Text(value, field, 128);
        if (key.Length > 0 && !keys.Add(key)) { Add("content.duplicate_key", field); }
        return key;
    }

    public Err? ToErr() {
        Err? result = null;
        for (var index = _errors.Count - 1; index >= 0; index--) {
            result = result is null ? _errors[index] : _errors[index].WithNext(result);
        }
        return result;
    }
}
