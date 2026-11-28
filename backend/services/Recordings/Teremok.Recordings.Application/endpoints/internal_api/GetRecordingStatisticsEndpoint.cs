using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class GetRecordingStatisticsEndpoint
{
    public static void MapGetRecordingStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/statistics", ["GET"], Handle).RequireAuthorization("Service").WithName("Recordings.GetRecordingStatistics");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Published roles, render counts/status totals only.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
