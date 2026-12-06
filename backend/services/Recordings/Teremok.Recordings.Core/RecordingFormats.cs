namespace Teremok.Recordings.Core;

public static class RecordingFormats
{
    public static bool IsSupported(string? format) => format is "mp3" or "wav" or "ogg";

    public static string ContentType(string format) => format switch {
        "mp3" => "audio/mpeg",
        "wav" => "audio/wav",
        "ogg" => "audio/ogg",
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };
}
