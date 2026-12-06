using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;

namespace Teremok.Auth.Application.endpoints.auth;

public static class GetMeEndpoint
{
    public static void MapGetMe(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/auth/me", Handle).RequireAuthorization("Session").WithName("Auth.Me");
    }

    private static async Task<IResult> Handle(HttpContext http, IUsersRepository users, CancellationToken ct) {
        var identity = AuthTokens.ReadIdentity(http.User);
        if (identity is null) { return AuthRequests.SessionRequired(http); }
        var user = await users.FindActiveUser(identity, ct);
        if (user is null ||
            !http.User.HasClaim("email_confirmed", user.EmailConfirmed ? "true" : "false") ||
            !http.User.HasClaim("must_change_password", user.MustChangePassword ? "true" : "false") ||
            !http.User.HasClaim("role", user.Role)) {
            return AuthRequests.SessionRequired(http);
        }
        return Results.Ok(UserResponse.From(user));
    }
}
