using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ChangePasswordEndpoint
{
    public static void MapChangePassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/change-password", Handle).RequireAuthorization("Session")
            .RequireRateLimiting(AuthRateLimits.ChangePassword)
            .WithValidatedRequest<Request, Input>().WithName("Auth.ChangePassword");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        IPasswordHasher<User> hasher, AuthTokens tokens, CancellationToken ct) {
        var input = http.Validated<Input>();
        var identity = AuthTokens.ReadIdentity(http.User);
        if (identity is null) { return AuthRequests.SessionRequired(http); }
        var user = await users.FindActiveUser(identity, ct);
        if (user is null) { return AuthRequests.SessionRequired(http); }
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, input.CurrentPassword) == PasswordVerificationResult.Failed) {
            return new Err("auth.invalid_current_password", ErrCategory.Validation, "currentPassword").ToHttpResult(http);
        }
        if (input.CurrentPassword == input.NewPassword) {
            return new Err("auth.password_unchanged", ErrCategory.Validation, "newPassword").ToHttpResult(http);
        }

        var refresh = AuthTokens.NewRefreshToken();
        var replacement = new NewSession(Guid.NewGuid(), AuthTokens.Hash(refresh));
        var updated = await users.ChangePassword(identity, hasher.HashPassword(user, input.NewPassword), replacement, ct);
        return updated is null ? AuthRequests.SessionRequired(http) :
            Results.Ok(tokens.CreateResponse(updated, replacement.Id, refresh));
    }

    private sealed record Request(string? CurrentPassword, string? NewPassword) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            var current = AuthRequests.Password(CurrentPassword, "currentPassword");
            var replacement = AuthRequests.Password(NewPassword, "newPassword");
            var errors = AuthRequests.Combine(current.IsErr(out var currentError) ? currentError : null,
                replacement.IsErr(out var replacementError) ? replacementError : null);
            return errors is null ? new Input(current.AsSuccess(), replacement.AsSuccess()) : errors;
        }
    }

    private sealed record Input(string CurrentPassword, string NewPassword);
}
