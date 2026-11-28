using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.publications;

public static class GetPublicationOperationEndpoint
{
    public static void MapGetPublicationOperation(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/publication-operations/{id:guid}", ["GET"], Handle).RequireAuthorization().WithName("DraftRecordings.GetPublicationOperation");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Own operation status and stable error code.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
