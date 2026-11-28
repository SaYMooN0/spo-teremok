using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ConfirmEmailEndpoint
{
    public static void MapConfirmEmail(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/confirm-email", ["POST"], Handle).AllowAnonymous().WithName("Auth.ConfirmEmail");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: One-use confirmation token; expires after 24 hours.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
