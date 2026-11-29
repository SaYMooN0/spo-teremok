using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.works;

public static class ListWorksEndpoint
{
    public static void MapListWorks(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/works", Handle).AllowAnonymous().WithName("Catalog.ListWorks");
    }

    private static async Task<IResult> Handle(HttpContext http, IWorksRepository works, CancellationToken ct) {
        var query = WorkRequests.Page(http.Request.Query, admin: false);
        if (query.IsErr(out var err)) { return err.ToHttpResult(http); }
        return Results.Ok(await works.ListPublic(query.AsSuccess(), ct));
    }
}
