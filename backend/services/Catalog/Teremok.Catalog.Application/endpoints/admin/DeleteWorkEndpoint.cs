using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class DeleteWorkEndpoint
{
    public static void MapDeleteWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/works/{id:guid}", ["DELETE"], Handle).RequireAuthorization("Admin").WithName("Catalog.DeleteWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Draft only; never delete Published.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
