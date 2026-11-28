using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class GetStatisticsEndpoint
{
    public static void MapGetStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/statistics", ["GET"], Handle).RequireAuthorization("Admin").WithName("Catalog.GetStatistics");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Aggregate internal counts; mark partial data, never substitute false zero.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
