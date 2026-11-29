using Teremok.Recordings.Core;
using Teremok.SharedCore.errs;
using Teremok.SharedStorage;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class GetRenderOutputEndpoint
{
    public static void MapGetRenderOutput(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/renders/{id:guid}/outputs/{index:int}", Handle)
            .AllowAnonymous().WithName("Recordings.GetRenderOutput");
    }

    private static async Task<IResult> Handle(Guid id, int index, HttpContext http, IRecordingsRepository repository,
        ObjectStorage storage, CancellationToken ct) {
        var output = index >= 0 ? await repository.GetOutput(id, index, ct) : null;
        if (output is null) {
            return RecordingResponses.Error(http, "recordings.output_not_found", ErrCategory.NotFound);
        }
        var download = string.Equals(http.Request.Query["download"], "true", StringComparison.OrdinalIgnoreCase);
        var fileName = $"teremok-{id:N}-{index + 1}.{output.Format}";
        return await storage.Serve(output.ObjectKey, http, download, fileName);
    }
}
