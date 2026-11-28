using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class ImportWorkEndpoint
{
    public static void MapImportWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/works/import", ["POST"], Handle).RequireAuthorization("Admin").WithName("Catalog.ImportWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: JSON only; validate-only; importKey idempotency; cannot overwrite Published.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
