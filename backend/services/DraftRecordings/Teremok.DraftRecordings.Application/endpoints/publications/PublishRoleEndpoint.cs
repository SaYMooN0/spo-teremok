using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Application.endpoints.publications;

public static class PublishRoleEndpoint
{
    public static void MapPublishRole(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/roles/{roleId:guid}/publications", ["POST"], Handle).RequireAuthorization().WithName("DraftRecordings.PublishRole");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Idempotency-Key; exact one own take per fragment; independent snapshots; optional deletion only after success.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
