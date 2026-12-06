using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ConfirmEmailEndpoint
{
    public static void MapConfirmEmail(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/confirm-email", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.Redeem)
            .WithValidatedRequest<Request, string>().WithName("Auth.ConfirmEmail");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users, CancellationToken ct) =>
        await users.ConfirmEmail(AuthTokens.Hash(http.Validated<string>()), ct)
            ? Results.NoContent() : AuthRequests.InvalidEmailToken(http);

    private sealed record Request(string? Token) : IValidatedRequest<string>
    {
        public ErrOr<string> Validate() => AuthRequests.Token(Token, "token");
    }
}
