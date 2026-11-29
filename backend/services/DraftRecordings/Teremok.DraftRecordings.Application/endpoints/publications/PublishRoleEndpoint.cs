using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Amazon.S3;
using Teremok.DraftRecordings.Core;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.ids;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Application.endpoints.publications;

public static class PublishRoleEndpoint
{
    public static void MapPublishRole(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/roles/{roleId:guid}/publications", Handle)
            .WithValidatedRequest<PublicationRequest, PublicationInput>()
            .RequireAuthorization().WithName("DraftRecordings.PublishRole");
    }

    private static async Task<IResult> Handle(
        Guid roleId, HttpContext http, ContentClient content, IDraftsRepository repository, ObjectStorage storage, CancellationToken ct) {
        var keys = http.Request.Headers["Idempotency-Key"];
        var key = keys.Count == 1 ? keys[0] : null;
        Err? errors = roleId == Guid.Empty ? new Err("validation.id", ErrCategory.Validation, "roleId") : null;
        if (key is not { Length: > 0 and <= 128 } || key.Any(c => c is < '!' or > '~' or ',')) {
            var error = new Err("validation.idempotency_key", ErrCategory.Validation, "idempotencyKey");
            return (errors?.WithNext(error) ?? error).ToHttpResult(http);
        }
        if (errors is not null) { return errors.ToHttpResult(http); }

        var owner = UserId.Create(http.User.UserId()).AsSuccess();
        var input = http.Validated<PublicationInput>();
        var requestHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { RoleId = roleId, input.TakeIds, input.DeleteSelected })));
        var prior = await repository.FindOperation(owner, key, ct);
        if (prior is not null) { return Accepted(prior, requestHash, http); }

        var displayName = http.User.FindFirstValue("name");
        if (string.IsNullOrWhiteSpace(displayName)) { return new Err("auth.required", ErrCategory.Unauthorized).ToHttpResult(http); }

        var result = await content.GetRole(roleId, ct);
        if (result.IsErr(out var contentError)) { return contentError.ToHttpResult(http); }
        var role = result.AsSuccess();
        var selected = await repository.FindSelected(owner, role.WorkId, roleId, input.TakeIds, ct);
        if (selected.Count != input.TakeIds.Length || selected.Count != role.FragmentIds.Length ||
            !selected.Select(item => item.FragmentId).ToHashSet().SetEquals(role.FragmentIds)) {
            return await ResolveChangedSelection(repository, owner, key, requestHash, http, ct);
        }

        var publicationId = Guid.NewGuid();
        var byFragment = selected.ToDictionary(take => take.FragmentId);
        var items = role.FragmentIds.Select(fragmentId => {
            var take = byFragment[fragmentId];
            var snapshotKey = $"publications/{publicationId}/{fragmentId}.{take.Format.Value}";
            return new PublicationItem(fragmentId, take.Id, snapshotKey, take.DurationMs, take.Format.Value);
        }).ToArray();

        await repository.TrackObjects(items.Select(item => item.ObjectKey).ToArray(), ct);
        try {
            foreach (var item in items) {
                await storage.Copy(byFragment[item.FragmentId].ObjectKey, item.ObjectKey, ct);
            }
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode == "NoSuchKey") {
            return await ResolveChangedSelection(repository, owner, key, requestHash, http, ct);
        }

        var operation = await repository.AddPublication(new RolePublication(publicationId, owner, displayName,
            role.WorkId, roleId, input.DeleteSelected, key, requestHash, items), http.TraceIdentifier, ct);
        return operation is null ? InvalidSelection(http) : Accepted(operation, requestHash, http);
    }

    private static async Task<IResult> ResolveChangedSelection(
        IDraftsRepository repository, UserId owner, string key, string requestHash, HttpContext http, CancellationToken ct) {
        var prior = await repository.FindOperation(owner, key, ct);
        return prior is null ? InvalidSelection(http) : Accepted(prior, requestHash, http);
    }

    private static IResult InvalidSelection(HttpContext http) =>
        new Err("publication.invalid_selection", ErrCategory.Conflict, "takeIds").ToHttpResult(http);

    private static IResult Accepted(PublicationOperation operation, string requestHash, HttpContext http) {
        if (!string.Equals(operation.RequestHash, requestHash, StringComparison.Ordinal)) {
            return new Err("request.idempotency_conflict", ErrCategory.Conflict, "idempotencyKey").ToHttpResult(http);
        }
        var statusUrl = $"/api/v1/publication-operations/{operation.Id}";
        return Results.Accepted(statusUrl, new { operation.Id, StatusUrl = statusUrl, operation.Status });
    }

    private sealed record PublicationRequest(Guid[]? TakeIds, bool DeleteSelected) : IValidatedRequest<PublicationInput>
    {
        public ErrOr<PublicationInput> Validate() {
            if (TakeIds is not { Length: > 0 } || TakeIds.Contains(Guid.Empty) || TakeIds.Distinct().Count() != TakeIds.Length) {
                return new Err("publication.invalid_selection", ErrCategory.Validation, "takeIds");
            }
            return new PublicationInput(TakeIds.Order().ToArray(), DeleteSelected);
        }
    }

    private sealed record PublicationInput(Guid[] TakeIds, bool DeleteSelected);
}
