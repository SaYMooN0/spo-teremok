using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class ClaimRenderEndpoint
{
    public static void MapClaimRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/render-jobs/claim", ["POST"], Handle).RequireAuthorization("Service").WithName("Recordings.ClaimRender");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Atomic lease; no more than four globally; do not hold transaction during FFmpeg.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
