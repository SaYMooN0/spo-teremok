using Teremok.Recordings.Core;
using Teremok.SharedApi.validation;
using Teremok.SharedCore.errs;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class CompleteRenderEndpoint
{
    public static void MapCompleteRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/internal/render-jobs/{id:guid}/complete", Handle)
            .WithValidatedRequest<Request, Input>()
            .RequireAuthorization("Service").WithName("Recordings.CompleteRender");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, IRecordingsRepository repository,
        CancellationToken ct) {
        var input = http.Validated<Input>();
        var result = await repository.Complete(id, input.LeaseToken, input.Outputs, ct);
        return RecordingResponses.FromLease(http, result);
    }

    private sealed record Input(Guid LeaseToken, OutputMetadata[] Outputs);

    private sealed record Request(Guid LeaseToken, OutputMetadata?[]? Outputs) : IValidatedRequest<Input>
    {
        public ErrOr<Input> Validate() {
            Err? errors = LeaseToken == Guid.Empty
                ? new Err("request.invalid_value", ErrCategory.Validation, "leaseToken") : null;
            if (Outputs is not { Length: > 0 } ||
                Outputs.Any(output => output is null || output.Index < 0 || output.DurationMs < 1 || output.ByteSize < 1)) {
                var err = new Err("recordings.invalid_outputs", ErrCategory.Validation, "outputs");
                errors = errors is null ? err : errors.WithNext(err);
            }
            return errors is null ? new Input(LeaseToken, Outputs!.Select(output => output!).ToArray()) : errors;
        }
    }
}
