using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Application.endpoints.internal_api;

public static class GetContentStatisticsEndpoint
{
    public static void MapGetContentStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/statistics", Handle).RequireAuthorization("Service")
            .WithName("TextWorkContent.GetContentStatistics");
    }

    private static async Task<IResult> Handle(IContentRepository contents, CancellationToken ct) =>
        Results.Ok(new { PublishedWorks = await contents.CountWorks(ct) });
}
