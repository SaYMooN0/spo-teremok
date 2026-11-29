using Teremok.Recordings.Core;
using Teremok.SharedApi.errors;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class ListWorkRendersEndpoint
{
    public static void MapListWorkRenders(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/works/{workId:guid}/renders", Handle).AllowAnonymous().WithName("Recordings.ListWorkRenders");
    }

    private static async Task<IResult> Handle(Guid workId, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var page = RecordingResponses.ReadPage(http.Request.Query);
        if (page.IsErr(out var error)) {
            return error.ToHttpResult(http);
        }
        var list = await repository.ListRenders(workId, null, page.AsSuccess(), ct);
        return Results.Ok(new { Items = list.Items.Select(RecordingResponses.Render), list.Total });
    }
}
