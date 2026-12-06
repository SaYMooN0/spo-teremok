using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class RefreshEndpoint
{
    public static void MapRefresh(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/refresh", Handle).AllowAnonymous()
            .RequireRateLimiting(AuthRateLimits.Refresh)
            .WithValidatedRequest<RefreshTokenRequest, string>().WithName("Auth.Refresh");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users,
        AuthTokens tokens, CancellationToken ct) {
        var refresh = http.Validated<string>();
        var successor = tokens.RefreshSuccessor(refresh);
        var session = await users.Refresh(AuthTokens.Hash(refresh), AuthTokens.Hash(successor), http.TraceIdentifier, ct);
        return session is null
            ? new Err("auth.invalid_refresh_token", ErrCategory.Unauthorized).ToHttpResult(http)
            : Results.Ok(tokens.CreateResponse(session.User, session.SessionId, session.UseSuccessor ? successor : refresh));
    }
}
