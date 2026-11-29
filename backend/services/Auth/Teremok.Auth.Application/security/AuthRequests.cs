using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.security;

internal static class AuthRequests
{
    public static ErrOr<string> Password(string? value, string field) => Length(value, 12, 128, field);
    public static ErrOr<string> DisplayName(string? value) => Length(value?.Trim(), 2, 60, "displayName");

    public static ErrOr<string> Token(string? value, string field) =>
        value is { Length: 43 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? ErrOr<string>.Success(value) : new Err("validation.invalid", ErrCategory.Validation, field);

    public static Err? Combine(params Err?[] errors) {
        Err? combined = null;
        foreach (var error in errors) {
            if (error is not null) { combined = combined is null ? error : combined.WithNext(error); }
        }
        return combined;
    }

    public static IResult SessionRequired(HttpContext http) =>
        new Err("auth.required", ErrCategory.Unauthorized).ToHttpResult(http);

    public static IResult InvalidEmailToken(HttpContext http) =>
        new Err("auth.invalid_token", ErrCategory.Validation, "token").ToHttpResult(http);

    private static ErrOr<string> Length(string? value, int min, int max, string field) =>
        value is not null && value.Length >= min && value.Length <= max ? ErrOr<string>.Success(value) :
            new Err("validation.length", ErrCategory.Validation, field,
                new Dictionary<string, object?> { ["min"] = min, ["max"] = max });
}

internal sealed record EmailRequest(string? Email) : IValidatedRequest<Email>
{
    public ErrOr<Email> Validate() => Core.users.Email.Create(Email);
}

internal sealed record RefreshTokenRequest(string? RefreshToken) : IValidatedRequest<string>
{
    public ErrOr<string> Validate() => AuthRequests.Token(RefreshToken, "refreshToken");
}
