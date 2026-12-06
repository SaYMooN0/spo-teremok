using Teremok.Recordings.Core;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class ListMyRendersEndpoint
{
    public static void MapListMyRenders(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/me/renders", Handle).RequireAuthorization().WithName("Recordings.ListMyRenders");
    }

    private static async Task<IResult> Handle(HttpContext http, IRecordingsRepository repository, CancellationToken ct) {
        var ownerId = RecordingResponses.Owner(http.User);
        if (ownerId is null) {
            return RecordingResponses.Error(http, "auth.unauthorized", ErrCategory.Unauthorized);
        }
        var page = RecordingResponses.ReadPage(http.Request.Query);
        if (page.IsErr(out var error)) {
            return error.ToHttpResult(http);
        }
        var list = await repository.ListRenders(null, ownerId, page.AsSuccess(), ct);
        return Results.Ok(new { Items = list.Items.Select(RecordingResponses.Render), list.Total });
    }
}
