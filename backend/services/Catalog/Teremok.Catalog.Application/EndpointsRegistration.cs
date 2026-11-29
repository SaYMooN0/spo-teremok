using Teremok.Catalog.Application.endpoints.works;
using Teremok.Catalog.Application.endpoints.internal_api;
using Teremok.Catalog.Application.endpoints.admin;

namespace Teremok.Catalog.Application;

public static class EndpointsRegistration
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder endpoints) {
        endpoints.MapListWorks();
        endpoints.MapGetWork();
        endpoints.MapListDraftWorks();
        endpoints.MapGetDraftWork();
        endpoints.MapCreateWork();
        endpoints.MapUpdateWork();
        endpoints.MapDeleteWork();
        endpoints.MapPublishWork();
        endpoints.MapImportWork();
        endpoints.MapGetStatistics();
        endpoints.MapGetWorkReadiness();
    }
}
