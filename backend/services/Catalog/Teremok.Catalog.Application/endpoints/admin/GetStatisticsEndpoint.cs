using System.Net.Http.Json;
using System.Text.Json;
using Teremok.Catalog.Core.works;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class GetStatisticsEndpoint
{
    public static void MapGetStatistics(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/api/v1/admin/statistics", Handle).RequireAuthorization("Admin")
            .WithName("Catalog.GetStatistics");
    }

    private static async Task<IResult> Handle(IWorksRepository works, IHttpClientFactory clients,
        ILoggerFactory loggers, CancellationToken ct) {
        var logger = loggers.CreateLogger(nameof(GetStatisticsEndpoint));
        var publishedWorks = works.CountPublished(ct);
        var users = Fetch<UserStatistics>(clients, "AUTH_API_URL", logger, ct);
        var drafts = Fetch<DraftStatistics>(clients, "DRAFTS_API_URL", logger, ct);
        var recordings = Fetch<RecordingStatistics>(clients, "RECORDINGS_API_URL", logger, ct);
        await Task.WhenAll(publishedWorks, users, drafts, recordings);

        var userCounts = await users;
        var draftCounts = await drafts;
        var recordingCounts = await recordings;
        var missing = new List<string>();
        if (userCounts?.Users is null) { missing.Add("auth"); }
        if (draftCounts?.Takes is null) { missing.Add("drafts"); }
        if (recordingCounts is not {
            PublishedRoles: not null, Renders: not null, Queued: not null,
            Running: not null, Failed: not null
        }) {
            missing.Add("recordings");
        }

        return Results.Ok(new {
            Users = userCounts?.Users,
            PublishedWorks = await publishedWorks,
            Takes = draftCounts?.Takes,
            PublishedRoles = recordingCounts?.PublishedRoles,
            Renders = recordingCounts?.Renders,
            Queued = recordingCounts?.Queued,
            Running = recordingCounts?.Running,
            Failed = recordingCounts?.Failed,
            Partial = missing.Count > 0,
            Unavailable = missing
        });
    }

    private static async Task<T?> Fetch<T>(IHttpClientFactory clients, string name, ILogger logger, CancellationToken ct)
        where T : class {
        using var client = clients.CreateClient(name);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try {
            return await client.GetFromJsonAsync<T>("/internal/statistics", timeout.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or IOException or JsonException or OperationCanceledException) {
            logger.LogWarning("[{LogKind}] Statistics unavailable for {Service}", "infrastructure", name);
            return null;
        }
    }

    private sealed record UserStatistics(long? Users);
    private sealed record DraftStatistics(long? Takes);
    private sealed record RecordingStatistics(long? PublishedRoles, long? Renders, long? Queued, long? Running, long? Failed);
}
