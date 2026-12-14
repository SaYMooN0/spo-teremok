using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class TakeSelectionEndpoint
{
    public static void MapTakeSelection(this IEndpointRouteBuilder endpoints) {
        const string path = "/api/v1/takes/{id:guid}/selection";
        endpoints.MapPut(path, Select).RequireAuthorization().WithName("DraftRecordings.SelectTake");
        endpoints.MapDelete(path, Deselect).RequireAuthorization().WithName("DraftRecordings.DeselectTake");
    }

    private static async Task<IResult> Select(Guid id, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        return await repository.Select(owner, id, ct)
            ? Results.NoContent()
            : new Err("take.not_found", ErrCategory.NotFound).ToHttpResult(http);
    }

    private static async Task<IResult> Deselect(Guid id, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        await repository.Deselect(UserId.Create(http.User.UserId()).AsSuccess(), id, ct);
        return Results.NoContent();
    }
}
