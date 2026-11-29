using Teremok.Recordings.Core;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class FailRenderEndpoint
{
    public static void MapFailRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/internal/render-jobs/{id:guid}/fail", Handle)
            .WithValidatedRequest<Request, Input>()
            .RequireAuthorization("Service").WithName("Recordings.FailRender");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var input = http.Validated<Input>();
        var result = await repository.Fail(id, input.LeaseToken, input.Transient, input.ErrorCode, ct);
        return RecordingResponses.FromLease(http, result);
    }

    private sealed record Input(Guid LeaseToken, bool Transient, string ErrorCode);

    private sealed record Request(Guid LeaseToken, bool Transient, string? ErrorCode) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            Err? errors = LeaseToken == Guid.Empty
                ? new Err("request.invalid_value", ErrCategory.Validation, "leaseToken") : null;
            if (ErrorCode is not ("recordings.render_invalid_input" or "recordings.render_encoding_failed"
                or "recordings.render_storage_unavailable" or "recordings.render_timeout" or "recordings.render_unavailable")) {
                var err = new Err("request.invalid_value", ErrCategory.Validation, "errorCode");
                errors = errors is null ? err : errors.WithNext(err);
            }

            return errors is null ? new Input(LeaseToken, Transient, ErrorCode!) : errors;
        }
    }
}
