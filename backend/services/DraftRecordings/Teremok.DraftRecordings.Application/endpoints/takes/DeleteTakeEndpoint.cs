using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class DeleteTakeEndpoint
{
    public static void MapDeleteTake(this IEndpointRouteBuilder endpoints) {
        endpoints.MapDelete("/api/v1/takes/{id:guid}", Handle)
            .RequireAuthorization().WithName("DraftRecordings.DeleteTake");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        return await repository.Delete(owner, id, ct)
            ? Results.NoContent()
            : new Err("take.not_found", ErrCategory.NotFound).ToHttpResult(http);
    }
}
