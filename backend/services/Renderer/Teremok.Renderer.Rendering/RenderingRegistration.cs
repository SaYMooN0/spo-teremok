using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.Renderer.Core;
using Teremok.SharedStorage;

namespace Teremok.Renderer.Rendering;

public static class RenderingRegistration
{
    public static IServiceCollection AddAudioRendering(this IServiceCollection services, IConfiguration configuration) {
        services.AddObjectStorage(configuration);
        var ffmpeg = configuration["Media:Ffmpeg"] ?? "ffmpeg";
        services.AddSingleton<IAudioRenderer>(provider => new AudioRenderer(
            provider.GetRequiredService<ObjectStorage>(), ffmpeg));
        return services;
    }
}
