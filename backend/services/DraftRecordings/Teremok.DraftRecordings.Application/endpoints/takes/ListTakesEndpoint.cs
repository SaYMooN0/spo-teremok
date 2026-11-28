using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class ListTakesEndpoint
{
    public static void MapListTakes(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/roles/{roleId:guid}/takes", ["GET"], Handle).RequireAuthorization().WithName("DraftRecordings.ListTakes");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Own takes only; sort date/duration/name and asc/desc.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
