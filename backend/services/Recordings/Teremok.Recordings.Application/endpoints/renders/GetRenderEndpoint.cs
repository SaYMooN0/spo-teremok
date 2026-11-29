using Teremok.Recordings.Core;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class GetRenderEndpoint
{
    public static void MapGetRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/renders/{id:guid}", Handle).AllowAnonymous().WithName("Recordings.GetRender");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var owner = RecordingResponses.Owner(http.User);
        var job = await repository.GetRender(id, RecordingResponses.CanViewPrivate(http.User), owner, ct);
        return job is null ? RecordingResponses.Error(http, "recordings.render_not_found", ErrCategory.NotFound)
            : Results.Ok(RecordingResponses.Render(job));
    }
}
