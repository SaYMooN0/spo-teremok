using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class DeleteWorkEndpoint
{
    public static void MapDeleteWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapDelete("/api/v1/admin/works/{id:guid}", Handle).RequireAuthorization("Admin").WithName("Catalog.DeleteWork");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        var deleted = await works.Delete(id, ct);
        return deleted.Error is { } err ? err.ToHttpResult(http) : Results.NoContent();
    }
}
