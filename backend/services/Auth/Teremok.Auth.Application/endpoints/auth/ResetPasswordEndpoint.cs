using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ResetPasswordEndpoint
{
    public static void MapResetPassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/reset-password", ["POST"], Handle).AllowAnonymous().WithName("Auth.ResetPassword");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: One-use token; revoke refresh sessions.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
