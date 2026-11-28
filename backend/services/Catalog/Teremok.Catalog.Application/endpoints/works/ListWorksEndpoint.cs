using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.works;

public static class ListWorksEndpoint
{
    public static void MapListWorks(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/works", ["GET"], Handle).AllowAnonymous().WithName("Catalog.ListWorks");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Published + content_ready only; search, sort, pagination.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
