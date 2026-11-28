using Teremok.SharedCore.errs;

namespace Teremok.SharedCore.ids;

public sealed record UserId
{
    public Guid Value { get; }
    private UserId(Guid value) { Value = value; }
    public static UserId New() => new(Guid.NewGuid());
    public static ErrOr<UserId> Create(Guid value, string? field = null) =>
        value == Guid.Empty ? new Err("validation.id", ErrCategory.Validation, field) : new UserId(value);
    public override string ToString() => Value.ToString();
}
