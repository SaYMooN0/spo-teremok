using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedCore.messaging;
using Teremok.SharedMessaging;

namespace Teremok.TextWorkContent.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddContentMessaging(this IServiceCollection services, IConfiguration config,
        Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handle) {
        services.AddOutboxDispatcher(config);
        services.AddKafkaConsumer(config, "teremok-content", ["teremok.works"], handle);
        return services;
    }
}
