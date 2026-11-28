using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class LogoutEndpoint
{
    public static void MapLogout(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/logout", ["POST"], Handle).RequireAuthorization().WithName("Auth.Logout");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Revoke current refresh session.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
