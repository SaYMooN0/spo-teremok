using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class RenameTakeEndpoint
{
    public static void MapRenameTake(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPatch("/api/v1/takes/{id:guid}", Handle)
            .WithValidatedRequest<RenameRequest, TakeName>()
            .RequireAuthorization().WithName("DraftRecordings.RenameTake");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IDraftsRepository repository, CancellationToken ct) {
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var take = await repository.Rename(owner, id, http.Validated<TakeName>(), ct);
        return take is null ? new Err("take.not_found", ErrCategory.NotFound).ToHttpResult(http) : Results.Ok(TakeResponse.From(take));
    }

    private sealed record RenameRequest(string? Name) : IValidatedRequest<TakeName>
    {
        public ErrOr<TakeName> Validate() => TakeName.Create(Name);
    }
}
