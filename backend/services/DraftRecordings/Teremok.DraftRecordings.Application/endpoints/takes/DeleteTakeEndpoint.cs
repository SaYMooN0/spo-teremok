using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class DeleteTakeEndpoint
{
    public static void MapDeleteTake(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/takes/{id:guid}", ["DELETE"], Handle).RequireAuthorization().WithName("DraftRecordings.DeleteTake");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Own take only; queue object deletion after SQL commit.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
