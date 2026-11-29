using Teremok.DraftRecordings.Core;

namespace Teremok.DraftRecordings.Application.endpoints.internal_api;

public static class GetDraftStatisticsEndpoint
{
    public static void MapGetDraftStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/statistics", Handle)
            .RequireAuthorization("Service").WithName("DraftRecordings.GetDraftStatistics");
    }

    private static async Task<IResult> Handle(IDraftsRepository repository, CancellationToken ct) =>
        Results.Ok(new { Takes = await repository.Count(ct) });
}
