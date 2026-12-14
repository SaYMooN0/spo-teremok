using Teremok.DraftRecordings.Application.endpoints.takes;
using Teremok.DraftRecordings.Application.endpoints.publications;
using Teremok.DraftRecordings.Application.endpoints.internal_api;

namespace Teremok.DraftRecordings.Application;

public static class EndpointsRegistration
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder endpoints) {
        endpoints.MapListTakes();
        endpoints.MapTakeSelection();
        endpoints.MapUploadTake();
        endpoints.MapRenameTake();
        endpoints.MapDeleteTake();
        endpoints.MapGetTakeAudio();
        endpoints.MapPublishRole();
        endpoints.MapGetPublicationOperation();
        endpoints.MapGetDraftStatistics();
    }
}
