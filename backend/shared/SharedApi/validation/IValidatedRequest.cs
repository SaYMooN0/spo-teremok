using Teremok.SharedCore.errs;

namespace Teremok.SharedApi.validation;

public interface IValidatedRequest<TInput> where TInput : notnull
{
    ErrOr<TInput> Validate();
}
