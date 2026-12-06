using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.SharedApi.validation;

namespace Teremok.Auth.Application.endpoints.auth;

public static class LogoutEndpoint
{
    public static void MapLogout(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/auth/logout", Handle).RequireAuthorization("Session")
            .WithValidatedRequest<RefreshTokenRequest, string>().WithName("Auth.Logout");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users, CancellationToken ct) {
        var identity = AuthTokens.ReadIdentity(http.User);
        if (identity is null) { return AuthRequests.SessionRequired(http); }
        await users.Logout(identity, AuthTokens.Hash(http.Validated<string>()), ct);
        return Results.NoContent();
    }
}
