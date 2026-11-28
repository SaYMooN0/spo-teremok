using Teremok.Recordings.Application.endpoints.publications;
using Teremok.Recordings.Application.endpoints.renders;
using Teremok.Recordings.Application.endpoints.internal_api;

namespace Teremok.Recordings.Application;

public static class EndpointsRegistration
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder endpoints) {
        endpoints.MapListRolePublications();
        endpoints.MapCreateRender();
        endpoints.MapListMyRenders();
        endpoints.MapListWorkRenders();
        endpoints.MapGetRender();
        endpoints.MapGetRenderOutput();
        endpoints.MapClaimRender();
        endpoints.MapHeartbeatRender();
        endpoints.MapCompleteRender();
        endpoints.MapFailRender();
        endpoints.MapGetRecordingStatistics();
    }
}
