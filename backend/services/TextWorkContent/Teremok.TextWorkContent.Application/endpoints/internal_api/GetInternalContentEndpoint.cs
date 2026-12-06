using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.endpoints.internal_api;

public static class GetInternalContentEndpoint
{
    public static void MapGetInternalContent(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/works/{workId:guid}/content", Handle).RequireAuthorization("Service")
            .WithName("TextWorkContent.GetInternalContent");
    }

    private static async Task<IResult> Handle(Guid workId, HttpContext http, IContentRepository contents,
        CancellationToken ct) {
        var work = await contents.GetWork(workId, ct);
        return work is null ? new Err("work.not_found", ErrCategory.NotFound).ToHttpResult(http) : Results.Ok(work);
    }
}
