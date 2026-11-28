using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class GetRenderOutputEndpoint
{
    public static void MapGetRenderOutput(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/renders/{id:guid}/outputs/{index:int}", ["GET"], Handle).AllowAnonymous().WithName("Recordings.GetRenderOutput");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Succeeded public output; Range and download disposition.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
