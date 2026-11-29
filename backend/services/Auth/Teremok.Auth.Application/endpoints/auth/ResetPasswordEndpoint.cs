using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ResetPasswordEndpoint
{
    public static void MapResetPassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/reset-password", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.Redeem)
            .WithValidatedRequest<Request, Input>().WithName("Auth.ResetPassword");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        IPasswordHasher<User> hasher, CancellationToken ct) {
        var input = http.Validated<Input>();
        var tokenHash = AuthTokens.Hash(input.Token);
        var user = await users.FindPasswordResetUser(tokenHash, ct);
        if (user is null) { return AuthRequests.InvalidEmailToken(http); }
        return await users.ResetPassword(tokenHash, hasher.HashPassword(user, input.NewPassword), ct)
            ? Results.NoContent() : AuthRequests.InvalidEmailToken(http);
    }

    private sealed record Request(string? Token, string? NewPassword) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            var token = AuthRequests.Token(Token, "token");
            var password = AuthRequests.Password(NewPassword, "newPassword");
            var errors = AuthRequests.Combine(token.IsErr(out var tokenError) ? tokenError : null,
                password.IsErr(out var passwordError) ? passwordError : null);
            return errors is null ? new Input(token.AsSuccess(), password.AsSuccess()) : errors;
        }
    }

    private sealed record Input(string Token, string NewPassword);
}
