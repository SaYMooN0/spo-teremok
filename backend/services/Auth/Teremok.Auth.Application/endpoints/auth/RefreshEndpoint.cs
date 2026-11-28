using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class RefreshEndpoint
{
    public static void MapRefresh(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/refresh", ["POST"], Handle).AllowAnonymous().WithName("Auth.Refresh");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Hash opaque refresh token, rotate atomically; handle parallel refresh safely.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
