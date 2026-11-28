using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class HeartbeatRenderEndpoint
{
    public static void MapHeartbeatRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/render-jobs/{id:guid}/heartbeat", ["POST"], Handle).RequireAuthorization("Service").WithName("Recordings.HeartbeatRender");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Validate lease token and extend expiry.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
