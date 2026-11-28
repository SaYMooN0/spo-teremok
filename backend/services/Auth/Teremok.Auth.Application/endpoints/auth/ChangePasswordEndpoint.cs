using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ChangePasswordEndpoint
{
    public static void MapChangePassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/change-password", ["POST"], Handle).RequireAuthorization().WithName("Auth.ChangePassword");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Verify old password; clear forced-change flag; revoke sessions.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
