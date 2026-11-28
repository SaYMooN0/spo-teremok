using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class LoginEndpoint
{
    public static void MapLogin(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/login", ["POST"], Handle).AllowAnonymous().WithName("Auth.Login");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Email + password; access 15m, rotating refresh 30d; tokens only to BFF/CLI.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
