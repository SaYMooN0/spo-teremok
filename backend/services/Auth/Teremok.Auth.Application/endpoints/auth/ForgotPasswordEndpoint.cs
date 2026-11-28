using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ForgotPasswordEndpoint
{
    public static void MapForgotPassword(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/forgot-password", ["POST"], Handle).AllowAnonymous().WithName("Auth.ForgotPassword");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Always generic response; reset token expires after 30 minutes.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
