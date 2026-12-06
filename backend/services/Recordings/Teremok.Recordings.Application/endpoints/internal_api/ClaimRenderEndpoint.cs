using Teremok.Recordings.Core;

namespace Teremok.Recordings.Application.endpoints.internal_api;

public static class ClaimRenderEndpoint
{
    public static void MapClaimRender(this IEndpointRouteBuilder endpoints) {
        endpoints.MapPost("/internal/render-jobs/claim", Handle)
            .RequireAuthorization("Service").WithName("Recordings.ClaimRender");
    }

    private static async Task<IResult> Handle(IRecordingsRepository repository, CancellationToken ct) {
        var claim = await repository.Claim(ct);
        return claim is null ? Results.NoContent() : Results.Ok(claim);
    }
}
