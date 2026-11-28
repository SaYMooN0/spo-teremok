using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class FailRenderEndpoint
{
    public static void MapFailRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/render-jobs/{id:guid}/fail", ["POST"], Handle).RequireAuthorization("Service").WithName("Recordings.FailRender");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Retry transient max 3 attempts; terminal RenderFailed through outbox.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
