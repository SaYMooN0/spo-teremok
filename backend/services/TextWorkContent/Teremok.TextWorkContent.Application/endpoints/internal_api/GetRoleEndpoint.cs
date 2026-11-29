using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.endpoints.internal_api;

public static class GetRoleEndpoint
{
    public static void MapGetRole(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/roles/{id:guid}", Handle).RequireAuthorization("Service")
            .WithName("TextWorkContent.GetRole");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IContentRepository contents,
        CancellationToken ct) {
        var role = await contents.GetRole(id, ct);
        return role is null
            ? new Err("content.role_not_found", ErrCategory.NotFound).ToHttpResult(http)
            : Results.Ok(role);
    }
}
