using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.publications;

public static class ListRolePublicationsEndpoint
{
    public static void MapListRolePublications(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/works/{workId:guid}/role-publications", ["GET"], Handle).RequireAuthorization().WithName("Recordings.ListRolePublications");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Public display names; immutable publication IDs selectable for render.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
