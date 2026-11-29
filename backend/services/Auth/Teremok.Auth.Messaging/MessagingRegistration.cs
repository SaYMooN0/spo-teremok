using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.SharedMessaging;

namespace Teremok.Auth.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddAuthMessaging(this IServiceCollection services, IConfiguration configuration) =>
        services.AddOutboxDispatcher(configuration);
}
