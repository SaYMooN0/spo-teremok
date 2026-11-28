using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.internal_api;

public static class GetUserStatisticsEndpoint
{
    public static void MapGetUserStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/internal/statistics", ["GET"], Handle).RequireAuthorization("Service").WithName("Auth.GetUserStatistics");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Counts only; service credential; no user emails.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
