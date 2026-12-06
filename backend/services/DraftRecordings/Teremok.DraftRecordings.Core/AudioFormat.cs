using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Core;

public sealed record AudioFormat
{
    public string Value { get; }
    public string ContentType { get; }

    private AudioFormat(string value, string contentType) {
        Value = value;
        ContentType = contentType;
    }

    public static ErrOr<AudioFormat> Create(string? value) => value switch {
        "mp3" => new AudioFormat("mp3", "audio/mpeg"),
        "wav" => new AudioFormat("wav", "audio/wav"),
        "ogg" => new AudioFormat("ogg", "audio/ogg"),
        _ => new Err("validation.audio_format", ErrCategory.Validation, "format")
    };
}
