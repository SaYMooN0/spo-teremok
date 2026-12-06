using Teremok.Recordings.Core;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class HeartbeatRenderEndpoint
{
    public static void MapHeartbeatRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/internal/render-jobs/{id:guid}/heartbeat", Handle)
            .WithValidatedRequest<Request, Guid>()
            .RequireAuthorization("Service").WithName("Recordings.HeartbeatRender");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var valid = await repository.Heartbeat(id, http.Validated<Guid>(), ct);
        return RecordingResponses.FromLease(http, valid ? LeaseResult.Applied : LeaseResult.Lost);
    }

    private sealed record Request(Guid LeaseToken) : IValidatedRequest<Guid>
    {
        public ErrOr<Guid> Validate() => LeaseToken == Guid.Empty
            ? new Err("request.invalid_value", ErrCategory.Validation, "leaseToken") : LeaseToken;
    }
}
