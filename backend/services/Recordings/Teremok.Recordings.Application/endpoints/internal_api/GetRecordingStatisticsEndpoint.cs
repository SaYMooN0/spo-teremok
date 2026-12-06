using Teremok.Recordings.Core;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class GetRecordingStatisticsEndpoint
{
    public static void MapGetRecordingStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/statistics", Handle)
            .RequireAuthorization("Service").WithName("Recordings.GetRecordingStatistics");
    }

    private static async Task<IResult> Handle(IRecordingsRepository repository, CancellationToken ct) =>
        Results.Ok(await repository.GetStatistics(ct));
}
