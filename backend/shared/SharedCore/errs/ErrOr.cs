using System.Diagnostics.CodeAnalysis;

namespace Teremok.SharedCore.errs;

public sealed class ErrOr<T> where T : notnull
{
    private readonly T? _value;
    private readonly Err? _err;

    private ErrOr(T value) {
        ArgumentNullException.ThrowIfNull(value);
        _value = value;
    }

    private ErrOr(Err err) {
        ArgumentNullException.ThrowIfNull(err);
        _err = err;
    }

    public static ErrOr<T> Success(T value) => new(value);
    public static ErrOr<T> Error(Err err) => new(err);
    public bool IsSuccess([MaybeNullWhen(false)] out T value) {
        value = _value!;
        return _err is null;
    }

    public bool IsErr([NotNullWhen(true)] out Err? err) {
        err = _err;
        return err is not null;
    }

    public T AsSuccess() => _err is null ? _value! :
        throw new InvalidOperationException("The result contains an error.");
    public TResult Match<TResult>(Func<T, TResult> success, Func<Err, TResult> error) =>
        _err is null ? success(_value!) : error(_err);
    public ErrOr<TNext> Bind<TNext>(Func<T, ErrOr<TNext>> next) where TNext : notnull =>
        _err is null ? next(_value!) : ErrOr<TNext>.Error(_err);
    public static implicit operator ErrOr<T>(T value) => Success(value);
    public static implicit operator ErrOr<T>(Err err) => Error(err);
}
