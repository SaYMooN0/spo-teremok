using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Auth.Application.endpoints.auth;

public static class UpdateProfileEndpoint
{
    public static void MapUpdateProfile(this IEndpointRouteBuilder endpoints) {
        endpoints.MapMethods("/api/v1/auth/profile", ["PATCH"], Handle).RequireAuthorization().WithName("Auth.UpdateProfile");
    }

    private static IResult Handle(HttpContext http) {
        // TODO: Update own display name, outbox UserDisplayNameChanged.
        // JSON endpoints follow Auth/RegisterEndpoint; keep business flow here, SQL in repositories.
        return Results.Json(new { errs = new[] { new { code = "scaffold.not_implemented" } },
            requestId = http.TraceIdentifier }, statusCode: StatusCodes.Status501NotImplemented);
    }
}
