using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.TextWorkContent.Application.endpoints.works;

public static class GetContentEndpoint
{
    public static void MapGetContent(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/works/{workId:guid}/content", ["GET"], Handle).AllowAnonymous().WithName("TextWorkContent.GetContent");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Read immutable published segments/roles/fragments.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
