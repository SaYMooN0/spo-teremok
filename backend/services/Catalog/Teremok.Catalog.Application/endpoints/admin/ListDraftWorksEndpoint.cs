using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class ListDraftWorksEndpoint
{
    public static void MapListDraftWorks(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/admin/works", Handle).RequireAuthorization("Admin").WithName("Catalog.ListDraftWorks");
    }

    private static async Task<IResult> Handle(HttpContext http, IWorksRepository works, CancellationToken ct) {
        var query = WorkRequests.Page(http.Request.Query, admin: true);
        if (query.IsErr(out var err)) { return err.ToHttpResult(http); }
        return Results.Ok(await works.ListAdmin(query.AsSuccess(), ct));
    }
}
