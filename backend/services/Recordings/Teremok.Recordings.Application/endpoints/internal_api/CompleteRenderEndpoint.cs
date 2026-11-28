using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class CompleteRenderEndpoint
{
    public static void MapCompleteRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/render-jobs/{id:guid}/complete", ["POST"], Handle).RequireAuthorization("Service").WithName("Recordings.CompleteRender");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Validate lease; persist outputs + RenderCompleted outbox atomically.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
