using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.works;

public static class GetWorkEndpoint
{
    public static void MapGetWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/works/{id:guid}", ["GET"], Handle).AllowAnonymous().WithName("Catalog.GetWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Public metadata, never unpublished draft.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
