using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.works;

public static class GetWorkEndpoint
{
    public static void MapGetWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/works/{id:guid}", Handle).AllowAnonymous().WithName("Catalog.GetWork");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        var work = await works.GetPublic(id, ct);
        return work is null ? WorkErrors.NotFound.ToHttpResult(http) : Results.Ok(work);
    }
}
