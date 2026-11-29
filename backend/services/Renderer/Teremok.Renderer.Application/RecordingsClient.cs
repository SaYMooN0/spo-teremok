using System.Net;
using System.Net.Http.Json;
using Teremok.Renderer.Core;

namespace Teremok.Renderer.Application;

internal sealed class RecordingsClient(IHttpClientFactory factory)
{
    public const string Name = "RECORDINGS_API_URL";

    public async Task<ClaimedRender?> Claim(CancellationToken ct) {
        using var client = factory.CreateClient(Name);
        using var response = await client.PostAsync("/internal/render-jobs/claim", null, ct);
        if (response.StatusCode == HttpStatusCode.NoContent) {
            return null;
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClaimedRender>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Recordings returned an empty claim.");
    }

    public Task<bool> Heartbeat(ClaimedRender job, CancellationToken ct) =>
        Post(job.Id, "heartbeat", new { job.LeaseToken }, ct);

    public Task<bool> Complete(ClaimedRender job, RenderedOutput[] outputs, CancellationToken ct) =>
        Post(job.Id, "complete", new { job.LeaseToken, Outputs = outputs }, ct);

    public Task<bool> Fail(ClaimedRender job, string errorCode, bool transient, CancellationToken ct) =>
        Post(job.Id, "fail", new { job.LeaseToken, Transient = transient, ErrorCode = errorCode }, ct);

    private async Task<bool> Post<T>(Guid jobId, string operation, T value, CancellationToken ct) {
        using var client = factory.CreateClient(Name);
        using var response = await client.PostAsJsonAsync($"/internal/render-jobs/{jobId:D}/{operation}", value, ct);
        if (response.StatusCode == HttpStatusCode.Conflict) {
            return false;
        }
        response.EnsureSuccessStatusCode();
        return true;
    }
}
