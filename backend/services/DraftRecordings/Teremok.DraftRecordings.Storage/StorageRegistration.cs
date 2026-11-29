using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedStorage;

namespace Teremok.DraftRecordings.Storage;

public static class StorageRegistration
{
    public static IServiceCollection AddDraftStorage(this IServiceCollection services, IConfiguration configuration) {
        services.AddObjectStorage(configuration);
        services.AddHostedService<ObjectCleanupWorker>();
        return services;
    }
}
