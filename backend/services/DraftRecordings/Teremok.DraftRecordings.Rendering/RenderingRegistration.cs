using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teremok.DraftRecordings.Core;

namespace Teremok.DraftRecordings.Rendering;

public static class RenderingRegistration
{
    public static IServiceCollection AddTakeAudio(this IServiceCollection services, IConfiguration configuration) {
        var ffprobe = configuration["Media:FfprobePath"] ?? "ffprobe";
        var ffmpeg = configuration["Media:FfmpegPath"] ?? "ffmpeg";
        services.AddSingleton<ITakeAudioProcessor>(_ => new TakeAudioProcessor(ffprobe, ffmpeg));
        return services;
    }
}
