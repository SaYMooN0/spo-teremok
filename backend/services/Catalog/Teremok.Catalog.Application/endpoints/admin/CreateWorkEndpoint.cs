using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class CreateWorkEndpoint
{
    public static void MapCreateWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/admin/works", Handle).RequireAuthorization("Admin")
            .WithValidatedRequest<CreateWorkEndpoint.Request, WorkInput>().WithName("Catalog.CreateWork");
    }

    private static async Task<IResult> Handle(HttpContext http, IWorksRepository works, CancellationToken ct) {
        var work = await works.Create(http.Validated<WorkInput>(), ct);
        return Results.Created($"/api/v1/admin/works/{work.Id}", work);
    }

    public sealed record Request(string? Title, string? Author, string? Description,
        RoleRequest?[]? Roles, SegmentRequest?[]? Segments) : IValidatedRequest<WorkInput>
    {
        public ErrOr<WorkInput> Validate() => new WorkDocumentRequest(Title, Author, Description, Roles, Segments).Validate();
    }
}
