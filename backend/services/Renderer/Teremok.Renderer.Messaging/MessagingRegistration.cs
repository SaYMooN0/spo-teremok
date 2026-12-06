using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedCore.messaging;
using Teremok.SharedMessaging;

namespace Teremok.Renderer.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddRendererMessaging(this IServiceCollection services, IConfiguration configuration,
        Func<IServiceProvider, KafkaEvent, CancellationToken, Task> handle) =>
        services.AddKafkaConsumer(configuration, "renderer", ["teremok.renders"], handle);
}
