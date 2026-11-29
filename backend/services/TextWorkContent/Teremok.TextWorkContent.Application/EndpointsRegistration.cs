using Teremok.TextWorkContent.Application.endpoints.works;
using Teremok.TextWorkContent.Application.endpoints.internal_api;

namespace Teremok.TextWorkContent.Application;

public static class EndpointsRegistration
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder endpoints) {
        endpoints.MapGetContent();
        endpoints.MapGetInternalContent();
        endpoints.MapGetFragment();
        endpoints.MapGetRole();
        endpoints.MapGetContentStatistics();
    }
}
