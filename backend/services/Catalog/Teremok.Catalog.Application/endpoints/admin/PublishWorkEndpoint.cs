using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class PublishWorkEndpoint
{
    public static void MapPublishWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/admin/works/{id:guid}/publish", ["POST"], Handle).RequireAuthorization("Admin").WithName("Catalog.PublishWork");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Freeze full document + WorkPublished outbox in one transaction.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
