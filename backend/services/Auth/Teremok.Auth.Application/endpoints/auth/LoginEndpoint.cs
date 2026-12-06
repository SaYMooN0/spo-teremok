using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.Auth.Application.endpoints.auth;

public static class LoginEndpoint
{
    private static readonly User Dummy = CreateDummy();

    public static void MapLogin(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/login", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.Login)
            .WithValidatedRequest<Request, Input>().WithName("Auth.Login");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        IPasswordHasher<User> hasher, AuthTokens tokens, AccountLoginLimiter limiter, CancellationToken ct) {
        var input = http.Validated<Input>();
        using var lease = limiter.Acquire(input.Email.Value);
        if (!lease.IsAcquired) { return AuthRateLimits.Rejection(http, lease); }

        var user = await users.FindByEmail(input.Email, ct);
        var candidate = user ?? Dummy;
        var verification = hasher.VerifyHashedPassword(candidate, candidate.PasswordHash, input.Password);
        if (user is null || verification == PasswordVerificationResult.Failed) {
            return InvalidCredentials(http);
        }

        var refresh = AuthTokens.NewRefreshToken();
        var session = new NewSession(Guid.NewGuid(), AuthTokens.Hash(refresh));
        var currentUser = await users.StartSession(user, session, ct);
        return currentUser is null ? InvalidCredentials(http) :
            Results.Ok(tokens.CreateResponse(currentUser, session.Id, refresh));
    }

    private static User CreateDummy() {
        var user = new User(UserId.New(), Email.Create("nobody@example.invalid").AsSuccess(), "Dummy",
            string.Empty, false, false, false);
        return user with { PasswordHash = new PasswordHasher<User>().HashPassword(user, AuthTokens.NewRefreshToken()) };
    }

    private static IResult InvalidCredentials(HttpContext http) =>
        new Err("auth.invalid_credentials", ErrCategory.Unauthorized).ToHttpResult(http);

    private sealed record Request(string? Email, string? Password) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            var email = Core.users.Email.Create(Email);
            var password = AuthRequests.Password(Password, "password");
            var errors = AuthRequests.Combine(email.IsErr(out var emailError) ? emailError : null,
                password.IsErr(out var passwordError) ? passwordError : null);
            return errors is null ? new Input(email.AsSuccess(), password.AsSuccess()) : errors;
        }
    }

    private sealed record Input(Email Email, string Password);
}
