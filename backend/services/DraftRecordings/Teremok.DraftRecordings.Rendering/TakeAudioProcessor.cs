using System.Globalization;
using System.Text.Json;
using Teremok.DraftRecordings.Core;
using Teremok.SharedCore.audio;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Rendering;

internal sealed class TakeAudioProcessor(string ffprobe, string ffmpeg) : ITakeAudioProcessor
{
    private const string InputFormats = "wav,mp3,ogg,matroska,webm";
    private const double Tolerance = 0.25;
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan DecodeTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ConvertTimeout = TimeSpan.FromMinutes(2);

    public async Task<ErrOr<long>> Convert(
        string inputPath, string outputPath, AudioFormat format, DurationRange range, CancellationToken ct) {
        double decodedDuration;
        try {
            var probe = await MediaProcess.Run(ffprobe, [
                "-v", "error", "-max_alloc", "67108864", "-protocol_whitelist", "file",
                "-format_whitelist", InputFormats, "-select_streams", "a:0",
                "-show_entries", "format=format_name,duration:stream=codec_name", "-of", "json", "-i", inputPath
            ], ProbeTimeout, ct);

            using var metadata = JsonDocument.Parse(probe);
            if (!metadata.RootElement.TryGetProperty("streams", out var streams) || streams.GetArrayLength() != 1 ||
                !metadata.RootElement.TryGetProperty("format", out var source) ||
                !source.TryGetProperty("format_name", out var formatName)) {
                return InvalidAudio();
            }
            var container = formatName.GetString();
            if (container == "matroska,webm" &&
                (!IsWebm(inputPath) || !streams[0].TryGetProperty("codec_name", out var codec) ||
                    codec.GetString() is not ("opus" or "vorbis"))) {
                return InvalidAudio();
            }
            if (container is not ("wav" or "mp3" or "ogg" or "matroska,webm")) { return InvalidAudio(); }

            if (source.TryGetProperty("duration", out var duration) && TryNumber(duration.GetString(), out var seconds) &&
                seconds > range.MaxSeconds + Tolerance) {
                return DurationError(range);
            }

            // WebM from MediaRecorder can omit duration. Count decoded samples to verify the
            // original length even when container timestamps or declared duration are inaccurate.
            var progress = await MediaProcess.Run(ffmpeg, [
                .. DecodeArguments(inputPath), "-t", "240.5", "-stats_period", "1", "-progress", "pipe:1", "-f", "null", "-"
            ], DecodeTimeout, ct);
            var time = progress.Split('\n').LastOrDefault(line => line.StartsWith("out_time_us=", StringComparison.Ordinal));
            if (time is null || !TryNumber(time["out_time_us=".Length..].Trim(), out var microseconds) || microseconds <= 0) {
                return InvalidAudio();
            }
            decodedDuration = microseconds / 1_000_000;
        }
        catch (MediaProcessException) { return InvalidAudio(); }
        catch (JsonException) { return InvalidAudio(); }
        catch (TimeoutException) { return InvalidAudio(); }

        if (decodedDuration < range.MinSeconds - Tolerance || decodedDuration > range.MaxSeconds + Tolerance) {
            return DurationError(range);
        }

        string[] encoder = format.Value switch {
            "mp3" => ["-c:a", "libmp3lame", "-b:a", "128k", "-ar", "48000", "-f", "mp3"],
            "wav" => ["-c:a", "pcm_s16le", "-ar", "48000", "-f", "wav"],
            "ogg" => ["-c:a", "libopus", "-b:a", "96k", "-vbr", "off", "-ar", "48000", "-f", "ogg"],
            _ => throw new InvalidOperationException("Unexpected audio format.")
        };
        try {
            await MediaProcess.Run(ffmpeg, [
                .. DecodeArguments(inputPath), "-ac", "1", "-map_metadata", "-1", "-map_chapters", "-1",
                "-threads", "1", .. encoder, "-n", outputPath
            ], ConvertTimeout, ct);
        }
        catch (MediaProcessException) { return InvalidAudio(); }
        catch (TimeoutException) { return InvalidAudio(); }

        return (long)Math.Round(decodedDuration * 1000);
    }

    private static string[] DecodeArguments(string path) => [
        "-hide_banner", "-loglevel", "error", "-xerror", "-nostdin", "-max_alloc", "67108864",
        "-filter_threads", "1", "-threads", "1", "-protocol_whitelist", "file",
        "-format_whitelist", InputFormats, "-i", path,
        "-map", "0:a:0", "-vn", "-sn", "-dn", "-af", "asetpts=N/SR/TB"
    ];

    private static bool TryNumber(string? text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    private static Err InvalidAudio() => new("audio.invalid", ErrCategory.Validation, "file");

    private static Err DurationError(DurationRange range) => new("audio.duration_out_of_range", ErrCategory.Validation, "file",
        new Dictionary<string, object?> { ["minSeconds"] = range.MinSeconds, ["maxSeconds"] = range.MaxSeconds });

    // WebM and Matroska share an FFmpeg demuxer. Read the bounded EBML header to check DocType.
    private static bool IsWebm(string path) {
        using var stream = File.OpenRead(path);
        if (ReadEbmlNumber(stream, false) != 0x1A45DFA3) { return false; }
        var size = ReadEbmlNumber(stream, true);
        if (size is <= 0 or > 4096 || size > stream.Length - stream.Position) { return false; }
        var end = stream.Position + size;
        while (stream.Position < end) {
            var id = ReadEbmlNumber(stream, false);
            var length = ReadEbmlNumber(stream, true);
            if (id <= 0 || length < 0 || length > end - stream.Position) { return false; }
            if (id == 0x4282) {
                return length == 4 && stream.ReadByte() == 'w' && stream.ReadByte() == 'e' &&
                    stream.ReadByte() == 'b' && stream.ReadByte() == 'm';
            }
            stream.Position += length;
        }
        return false;
    }

    private static long ReadEbmlNumber(Stream stream, bool clearMarker) {
        var first = stream.ReadByte();
        if (first <= 0) { return -1; }
        var marker = 128;
        var length = 1;
        while ((first & marker) == 0) {
            marker >>= 1;
            length++;
        }
        long value = clearMarker ? first & (marker - 1) : first;
        for (var remaining = 1; remaining < length; remaining++) {
            var next = stream.ReadByte();
            if (next < 0) { return -1; }
            value = (value << 8) | (byte)next;
        }
        return value;
    }
}
