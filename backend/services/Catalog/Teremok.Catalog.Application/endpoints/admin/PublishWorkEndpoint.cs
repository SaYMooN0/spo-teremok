using System.Text.Json;
using Teremok.Catalog.Core.works;
using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.SharedCore.work;

namespace Teremok.Catalog.Application.endpoints.admin;

public static class PublishWorkEndpoint
{
    // Reserve space for the event envelope and Kafka record headers under the default broker limit.
    private const int SnapshotMaxBytes = 990_000;

    public static void MapPublishWork(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/api/v1/admin/works/{id:guid}/publish", Handle).RequireAuthorization("Admin").WithName("Catalog.PublishWork");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IWorksRepository works, CancellationToken ct) {
        var work = await works.GetAdmin(id, ct);
        if (work is null) { return WorkErrors.NotFound.ToHttpResult(http); }
        if (work.Status == "Published") { return WorkErrors.Immutable.ToHttpResult(http); }
        var validated = work.ToRequest().Validate(complete: true);
        if (validated.IsErr(out var inputError)) { return inputError.ToHttpResult(http); }
        if (JsonSerializer.SerializeToUtf8Bytes(work.Snapshot(DateTimeOffset.UtcNow), WorkJson.Options).Length >
            SnapshotMaxBytes) {
            return new Err("content.work_too_large", ErrCategory.PayloadTooLarge, "segments",
                new Dictionary<string, object?> { ["maxBytes"] = SnapshotMaxBytes }).ToHttpResult(http);
        }
        var result = await works.Publish(work, http.TraceIdentifier, ct);
        return result.Match<IResult>(published => Results.Accepted($"/api/v1/admin/works/{id}", published),
            err => err.ToHttpResult(http));
    }
}
