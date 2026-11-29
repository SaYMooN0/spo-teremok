using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedCore.messaging;
using Teremok.SharedMessaging;

namespace Teremok.Recordings.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddRecordingsMessaging(this IServiceCollection services, IConfiguration configuration,
        Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handle) {
        services.AddOutboxDispatcher(configuration);
        return services.AddKafkaConsumer(configuration, "recordings", ["teremok.roles", "teremok.users"], handle);
    }
}
