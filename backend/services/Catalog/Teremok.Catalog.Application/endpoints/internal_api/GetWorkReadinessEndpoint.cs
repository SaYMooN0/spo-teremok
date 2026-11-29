using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;

namespace Teremok.Catalog.Application.endpoints.internal_api;

public static class GetWorkReadinessEndpoint
{
    public static void MapGetWorkReadiness(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/works/{id:guid}/ready", Handle).RequireAuthorization("Service").WithName("Catalog.GetWorkReadiness");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        return await works.GetPublic(id, ct) is null ? WorkErrors.NotFound.ToHttpResult(http) : Results.NoContent();
    }
}
