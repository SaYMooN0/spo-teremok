namespace Teremok.SharedCore.errs;

// Adapted from Vokimi: codes/args, not server-localized messages; immutable error chain.
public sealed record Err
{
    public string Code { get; }
    public ErrCategory Category { get; }
    public string? Field { get; }
    public IReadOnlyDictionary<string, object?>? Args { get; }
    public Err? Next { get; private init; }

    public Err(string code, ErrCategory category, string? field = null,
        IReadOnlyDictionary<string, object?>? args = null) {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        Category = category;
        Field = field;
        Args = args is null ? null :
            new System.Collections.ObjectModel.ReadOnlyDictionary<string, object?>(
                new Dictionary<string, object?>(args));
    }

    public Err WithNext(Err next) {
        ArgumentNullException.ThrowIfNull(next);
        return this with { Next = Next is null ? next : Next.WithNext(next) };
    }

    public IEnumerable<Err> Flatten() {
        for (Err? current = this; current is not null; current = current.Next) {
            yield return current;
        }
    }
}
