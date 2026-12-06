using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Application.endpoints.auth;

public static class RegisterEndpoint
{
    public static void MapRegister(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/register", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.Registration)
            .WithValidatedRequest<Request, Input>().WithName("Auth.Register");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        IPasswordHasher<User> passwordHasher, AuthTokens tokens, CancellationToken ct) {
        var input = http.Validated<Input>();
        var user = new User(UserId.New(), input.Email, input.DisplayName, string.Empty, false, false, false);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, input.Password) };
        var token = tokens.NewEmailToken(EmailTokenPurpose.Confirmation);
        var saved = await users.Register(user, token, http.TraceIdentifier, ct);
        return saved.Error is { } error
            ? error.ToHttpResult(http)
            : Results.Accepted(value: new { userId = user.Id.Value });
    }

    private sealed record Request(string? Email, string? Password, string? DisplayName) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            var email = Core.users.Email.Create(Email);
            var password = AuthRequests.Password(Password, "password");
            var displayName = AuthRequests.DisplayName(DisplayName);
            var errors = AuthRequests.Combine(email.IsErr(out var emailError) ? emailError : null,
                password.IsErr(out var passwordError) ? passwordError : null,
                displayName.IsErr(out var nameError) ? nameError : null);
            return errors is null ? new Input(email.AsSuccess(), password.AsSuccess(), displayName.AsSuccess()) : errors;
        }
    }

    private sealed record Input(Email Email, string Password, string DisplayName);
}
