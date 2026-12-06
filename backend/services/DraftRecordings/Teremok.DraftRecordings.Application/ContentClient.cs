using System.Net;
using System.Text.Json;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.DraftRecordings.Application;

internal sealed class ContentClient(IHttpClientFactory clients, ILogger<ContentClient> logger)
{
    internal const string Service = "CONTENT_API_URL";

    public Task<ErrOr<FragmentDetails>> GetFragment(Guid id, CancellationToken ct) =>
        Get<FragmentDetails>($"/internal/fragments/{id}", ct);

    public Task<ErrOr<RoleDetails>> GetRole(Guid id, CancellationToken ct) =>
        Get<RoleDetails>($"/internal/roles/{id}", ct);

    private async Task<ErrOr<T>> Get<T>(string path, CancellationToken ct) where T : class {
        using var client = clients.CreateClient(Service);
        try {
            using var response = await client.GetAsync(path, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) {
                return new Err("request.not_found", ErrCategory.NotFound);
            }
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
            return result ?? throw new JsonException("Content service returned an empty response.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException ||
            (ex is OperationCanceledException && !ct.IsCancellationRequested)) {
            logger.LogWarning("[{LogKind}] Content service lookup failed ({ErrorType})",
                "infrastructure", ex.GetType().Name);
            return new Err("content.unavailable", ErrCategory.Unexpected);
        }
    }
}
