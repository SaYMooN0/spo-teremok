using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedStorage;

namespace Teremok.Recordings.Storage;

public static class StorageRegistration
{
    public static IServiceCollection AddRecordingStorage(this IServiceCollection services, IConfiguration configuration) {
        services.AddObjectStorage(configuration);
        return services.AddHostedService<ObjectCleanupWorker>();
    }
}
