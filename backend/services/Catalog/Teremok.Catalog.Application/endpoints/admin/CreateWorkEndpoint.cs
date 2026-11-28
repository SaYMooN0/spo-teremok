using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class CreateWorkEndpoint
{
    public static void MapCreateWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/works", ["POST"], Handle).RequireAuthorization("Admin").WithName("Catalog.CreateWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Create Draft only.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
