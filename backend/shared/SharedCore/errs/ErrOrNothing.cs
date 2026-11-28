namespace Teremok.SharedCore.errs;

public sealed class ErrOrNothing
{
    public Err? Error { get; }
    private ErrOrNothing(Err? error) { Error = error; }
    public static ErrOrNothing Nothing { get; } = new(null);
    public static ErrOrNothing FromError(Err error) {
        ArgumentNullException.ThrowIfNull(error);
        return new(error);
    }
    public static implicit operator ErrOrNothing(Err error) => FromError(error);
}
