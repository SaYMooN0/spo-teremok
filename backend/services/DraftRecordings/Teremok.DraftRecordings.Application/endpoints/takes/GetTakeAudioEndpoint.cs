using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class GetTakeAudioEndpoint
{
    public static void MapGetTakeAudio(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/takes/{id:guid}/audio", ["GET"], Handle).RequireAuthorization().WithName("DraftRecordings.GetTakeAudio");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Owner only; stream with Range support.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
