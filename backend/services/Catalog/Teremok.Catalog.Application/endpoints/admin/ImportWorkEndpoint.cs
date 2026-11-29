using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class ImportWorkEndpoint
{
    public static void MapImportWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/admin/works/import", Handle).RequireAuthorization("Admin")
            .WithValidatedRequest<Request, WorkImportInput>().WithName("Catalog.ImportWork");
    }

    private static async Task<IResult> Handle(HttpContext http, IWorksRepository works, CancellationToken ct) {
        var query = http.Request.Query["validateOnly"];
        if (query.Count > 0) {
            if (query.Count != 1 || !bool.TryParse(query[0], out var validateOnly)) {
                return new Err("validation.invalid", ErrCategory.Validation, "validateOnly").ToHttpResult(http);
            }
            if (validateOnly) { return Results.Ok(new { Valid = true }); }
        }

        var result = await works.Import(http.Validated<WorkImportInput>(), ct);
        return result.Match<IResult>(Results.Ok, err => err.ToHttpResult(http));
    }

    public sealed record Request(int? SchemaVersion, string? ImportKey, string? Title, string? Author,
        string? Description, RoleRequest?[]? Roles, SegmentRequest?[]? Segments) : IValidatedRequest<WorkImportInput>
    {
        public ErrOr<WorkImportInput> Validate() =>
            new WorkImportDocument(SchemaVersion, ImportKey, Title, Author, Description, Roles, Segments).Validate();
    }
}
