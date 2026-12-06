using System.Net;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.endpoints.works;

public static class GetContentEndpoint
{
    public static void MapGetContent(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/works/{workId:guid}/content", Handle).AllowAnonymous()
            .WithName("TextWorkContent.GetContent");
    }

    private static async Task<IResult> Handle(Guid workId, HttpContext http, IContentRepository contents,
        IHttpClientFactory clients, CancellationToken ct) {
        using var catalog = clients.CreateClient("CATALOG_API_URL");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try {
            using var response = await catalog.GetAsync($"/internal/works/{workId}/ready",
                HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode == HttpStatusCode.NotFound) { return NotFound(http); }
            if (response.StatusCode != HttpStatusCode.NoContent) { return Unavailable(http); }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or IOException or OperationCanceledException) {
            return Unavailable(http);
        }
        var work = await contents.GetWork(workId, ct);
        return work is null ? NotFound(http) : Results.Ok(work);
    }

    private static IResult NotFound(HttpContext http) =>
        new Err("work.not_found", ErrCategory.NotFound).ToHttpResult(http);

    private static IResult Unavailable(HttpContext http) => Results.Json(new {
        Errs = new[] { new { Code = "work.readiness_unavailable" } },
        RequestId = http.TraceIdentifier
    }, statusCode: StatusCodes.Status503ServiceUnavailable);
}
