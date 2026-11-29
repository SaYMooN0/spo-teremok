using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedCore.messaging;
using Teremok.SharedMessaging;

namespace Teremok.DraftRecordings.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddDraftMessaging(
        this IServiceCollection services, IConfiguration config, Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handler) {
        services.AddOutboxDispatcher(config);
        services.AddKafkaConsumer(config, "teremok.drafts", ["teremok.roles"], handler);
        return services;
    }
}
