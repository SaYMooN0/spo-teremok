using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Teremok.SharedApi.logging;

public static class ServiceLogging
{
    public static void AddServiceConsole(this ILoggingBuilder logging) {
        logging.ClearProviders();
        logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.None);
        logging.AddFilter("Microsoft.AspNetCore.Routing", LogLevel.Warning);
        logging.AddJsonConsole(options => {
            options.IncludeScopes = false;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
            options.UseUtcTimestamp = true;
        });
    }

    public static void LogWhenReady(this IHost host) {
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(ServiceLogging));
        lifetime.ApplicationStarted.Register(() => logger.LogInformation("[{LogKind}] Service ready", "infrastructure"));
    }
}
