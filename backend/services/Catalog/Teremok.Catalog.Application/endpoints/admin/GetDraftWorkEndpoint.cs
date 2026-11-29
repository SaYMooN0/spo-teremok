using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class GetDraftWorkEndpoint
{
    public static void MapGetDraftWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/admin/works/{id:guid}", Handle).RequireAuthorization("Admin").WithName("Catalog.GetDraftWork");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        var work = await works.GetAdmin(id, ct);
        return work is null ? WorkErrors.NotFound.ToHttpResult(http) : Results.Ok(work);
    }
}
