using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class CreateRenderEndpoint
{
    public static void MapCreateRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/renders", ["POST"], Handle).RequireAuthorization().WithName("Recordings.CreateRender");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Idempotency-Key; all roles; MP3/WAV/OGG; full or by segment; RenderRequested outbox.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
