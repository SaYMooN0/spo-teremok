using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.TextWorkContent.Application.endpoints.internal_api;

public static class GetContentStatisticsEndpoint
{
    public static void MapGetContentStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/statistics", ["GET"], Handle).RequireAuthorization("Service").WithName("TextWorkContent.GetContentStatistics");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Aggregate published content count.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
