using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Application.endpoints.publications;

public static class GetPublicationOperationEndpoint
{
    public static void MapGetPublicationOperation(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/publication-operations/{id:guid}", Handle)
            .RequireAuthorization().WithName("DraftRecordings.GetPublicationOperation");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var operation = await repository.FindOperation(owner, id, ct);
        return operation is null
            ? new Err("publication.not_found", ErrCategory.NotFound).ToHttpResult(http)
            : Results.Ok(new { operation.Id, operation.Status, operation.ErrorCode });
    }
}
