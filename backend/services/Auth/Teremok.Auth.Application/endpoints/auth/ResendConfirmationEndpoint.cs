using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class ResendConfirmationEndpoint
{
    public static void MapResendConfirmation(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/resend-confirmation", ["POST"], Handle).AllowAnonymous().WithName("Auth.ResendConfirmation");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Rate limit; do not reveal whether an email exists.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
