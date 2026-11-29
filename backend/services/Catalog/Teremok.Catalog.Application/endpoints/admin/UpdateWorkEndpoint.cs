using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class UpdateWorkEndpoint
{
    public static void MapUpdateWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPut("/api/v1/admin/works/{id:guid}", Handle).RequireAuthorization("Admin")
            .WithValidatedRequest<CreateWorkEndpoint.Request, WorkInput>().WithName("Catalog.UpdateWork");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        var saved = await works.Update(id, http.Validated<WorkInput>(), ct);
        return saved.Match<IResult>(Results.Ok, err => err.ToHttpResult(http));
    }
}
