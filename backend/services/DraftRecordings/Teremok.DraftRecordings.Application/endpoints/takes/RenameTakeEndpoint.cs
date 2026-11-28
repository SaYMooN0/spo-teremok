using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class RenameTakeEndpoint
{
    public static void MapRenameTake(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/takes/{id:guid}", ["PATCH"], Handle).RequireAuthorization().WithName("DraftRecordings.RenameTake");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Own take; name 1-80 characters, never expose source filename.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
