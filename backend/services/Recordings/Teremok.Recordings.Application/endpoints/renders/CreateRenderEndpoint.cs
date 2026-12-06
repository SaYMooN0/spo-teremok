using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Teremok.Recordings.Core;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Recordings.Application.endpoints.renders;

public static class CreateRenderEndpoint
{
    internal const string ContentClient = "CONTENT_API_URL";

    public static void MapCreateRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/renders", Handle).RequireAuthorization()
            .WithValidatedRequest<Request, RenderCreation>().WithName("Recordings.CreateRender");
    }

    private static async Task<IResult> Handle(HttpContext http, IRecordingsRepository repository,
        IHttpClientFactory clients, ILoggerFactory loggers, CancellationToken ct) {
        var ownerId = RecordingResponses.Owner(http.User);
        if (ownerId is null) {
            return RecordingResponses.Error(http, "auth.unauthorized", ErrCategory.Unauthorized);
        }
        var key = http.Request.Headers["Idempotency-Key"];
        if (key.Count != 1 || key[0] is not { Length: > 0 and <= 200 } idempotencyKey ||
            idempotencyKey.Any(character => character is < '!' or > '~' or ',')) {
            return RecordingResponses.Error(http, "request.invalid_value", ErrCategory.Validation, "Idempotency-Key");
        }

        var creation = http.Validated<RenderCreation>();
        var requestHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(creation)));
        var existing = await repository.FindCreation(ownerId.Value, idempotencyKey, requestHash, ct);
        if (existing is not null) {
            return RecordingResponses.Created(http, existing);
        }

        PublishedContent? content;
        var logger = loggers.CreateLogger("Recordings.WorkContent");
        try {
            using var client = clients.CreateClient(ContentClient);
            using var response = await client.GetAsync($"/api/v1/works/{creation.WorkId:D}/content", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) {
                return RecordingResponses.Error(http, "content.work_not_found", ErrCategory.NotFound);
            }
            response.EnsureSuccessStatusCode();
            content = await response.Content.ReadFromJsonAsync<PublishedContent>(cancellationToken: ct);
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or JsonException or OperationCanceledException) {
            logger.LogWarning("[{LogKind}] Could not load published content for {WorkId} ({ErrorType}), request {RequestId}",
                "infrastructure", creation.WorkId, error.GetType().Name, http.TraceIdentifier);
            return RecordingResponses.Error(http, "recordings.content_unavailable", ErrCategory.Unexpected);
        }
        if (content is null || content.WorkId != creation.WorkId) {
            logger.LogError("[{LogKind}] Content returned a different work for {WorkId}, request {RequestId}",
                "error", creation.WorkId, http.TraceIdentifier);
            return RecordingResponses.Error(http, "recordings.content_unavailable", ErrCategory.Unexpected);
        }

        var displayName = http.User.FindFirstValue("name") ?? "";
        var result = await repository.CreateRender(ownerId.Value, displayName, idempotencyKey, requestHash,
            creation, content, http.TraceIdentifier, ct);
        return RecordingResponses.Created(http, result);
    }

    private sealed record Request(Guid WorkId, Guid[]? PublicationIds, string? Format, bool SplitBySegment)
        : IValidatedRequest<RenderCreation>
    {
        public ErrOr<RenderCreation> Validate() {
            Err? errors = null;
            void Add(string code, string field) {
                var err = new Err(code, ErrCategory.Validation, field);
                errors = errors is null ? err : errors.WithNext(err);
            }

            if (WorkId == Guid.Empty) {
                Add("request.invalid_value", "workId");
            }
            if (PublicationIds is not { Length: > 0 } ids ||
                ids.Any(id => id == Guid.Empty) || ids.Distinct().Count() != ids.Length) {
                Add("recordings.invalid_selections", "publicationIds");
            }
            if (!RecordingFormats.IsSupported(Format)) {
                Add("recordings.invalid_format", "format");
            }
            return errors is null ? new RenderCreation(WorkId, PublicationIds!.Order().ToArray(), Format!, SplitBySegment) : errors;
        }
    }
}
