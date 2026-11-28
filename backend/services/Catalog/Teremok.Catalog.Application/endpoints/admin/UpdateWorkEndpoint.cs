using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class UpdateWorkEndpoint
{
    public static void MapUpdateWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/works/{id:guid}", ["PUT"], Handle).RequireAuthorization("Admin").WithName("Catalog.UpdateWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Published is fully immutable; preserve content IDs by keys.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
