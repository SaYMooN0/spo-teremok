using Teremok.SharedApi.errors;
using Teremok.SharedCore.errs;
using Teremok.TextWorkContent.Application.fragments;

namespace Teremok.TextWorkContent.Application.endpoints.internal_api;

public static class GetFragmentEndpoint
{
    public static void MapGetFragment(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGet("/internal/fragments/{id:guid}", Handle).RequireAuthorization("Service")
            .WithName("TextWorkContent.GetFragment");
    }

    private static async Task<IResult> Handle(Guid id, HttpContext http, FragmentReader fragments,
        CancellationToken ct) {
        var fragment = await fragments.Get(id, ct);
        return fragment is null
            ? new Err("content.fragment_not_found", ErrCategory.NotFound).ToHttpResult(http)
            : Results.Ok(fragment);
    }
}
