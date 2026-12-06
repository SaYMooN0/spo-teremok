using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Application.endpoints.takes;

public static class GetTakeAudioEndpoint
{
    public static void MapGetTakeAudio(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/takes/{id:guid}/audio", Handle)
            .RequireAuthorization().WithName("DraftRecordings.GetTakeAudio");
    }

    private static async Task<IResult> Handle(
        Guid id, HttpContext http, IDraftsRepository repository, ObjectStorage storage, CancellationToken ct) {
        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var take = await repository.Find(owner, id, ct);
        if (take is null) { return new Err("take.not_found", ErrCategory.NotFound).ToHttpResult(http); }

        var download = http.Request.Query["download"] == "true";
        var result = await storage.Serve(take.ObjectKey, http, download, $"take-{take.Id}.{take.Format.Value}");
        if (result is IStatusCodeHttpResult { StatusCode: StatusCodes.Status416RangeNotSatisfiable }) {
            http.Response.Headers.ContentRange = $"bytes */{take.ByteSize}";
        }
        return result;
    }
}
