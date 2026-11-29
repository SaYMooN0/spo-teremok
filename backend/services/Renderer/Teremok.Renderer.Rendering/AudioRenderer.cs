using System.Net;
using Amazon.S3;
using Teremok.Renderer.Core;
using Teremok.SharedCore.audio;
using Teremok.SharedStorage;

namespace Teremok.Renderer.Rendering;

internal sealed class AudioRenderer(ObjectStorage storage, string ffmpeg) : IAudioRenderer
{
    private const int BytesPerMillisecond = 96; // Signed 16-bit mono at 48 kHz.
    private static readonly TimeSpan DecodeTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan EncodeTimeout = TimeSpan.FromMinutes(30);

    public async Task<RenderedOutput[]> Render(ClaimedRender job, CancellationToken ct) {
        var (encoder, contentType) = job.Format switch {
            "mp3" => (new[] { "-codec:a", "libmp3lame", "-b:a", "128k" }, "audio/mpeg"),
            "wav" => (new[] { "-codec:a", "pcm_s16le", "-rf64", "auto" }, "audio/wav"),
            "ogg" => (new[] { "-codec:a", "libopus", "-b:a", "96k" }, "audio/ogg"),
            _ => throw new RenderException("recordings.render_encoding_failed", transient: false)
        };
        var directory = Directory.CreateTempSubdirectory("teremok-render-");
        try {
            var source = Path.Combine(directory.FullName, "input-audio");
            var normalized = Path.Combine(directory.FullName, "fragment.pcm");
            var combined = Path.Combine(directory.FullName, "part.pcm");
            var output = Path.Combine(directory.FullName, $"output.{job.Format}");
            var outputs = new List<RenderedOutput>();
            foreach (var part in job.Parts) {
                var samples = await Combine(part, source, normalized, combined, ct);
                try {
                    await MediaProcess.Run(ffmpeg, [
                        "-nostdin", "-hide_banner", "-loglevel", "error", "-y",
                        "-f", "s16le", "-ac", "1", "-ar", "48000", "-i", combined,
                        "-map", "0:a:0", "-vn", "-ac", "1", "-ar", "48000", "-threads", "1", .. encoder, output
                    ], EncodeTimeout, ct);
                }
                catch (MediaProcessException error) {
                    throw new RenderException("recordings.render_encoding_failed", transient: false, error);
                }

                var size = new FileInfo(output).Length;
                if (size == 0) {
                    throw new RenderException("recordings.render_encoding_failed", transient: false);
                }
                await storage.Put(part.ObjectKey, output, contentType, ct);
                outputs.Add(new RenderedOutput(part.Index, Math.Max(1, samples / BytesPerMillisecond), size));
                File.Delete(output);
            }
            return outputs.ToArray();
        }
        catch (AmazonS3Exception error) {
            throw new RenderException("recordings.render_storage_unavailable", transient: true, error);
        }
        catch (TimeoutException error) {
            throw new RenderException("recordings.render_timeout", transient: true, error);
        }
        catch (IOException error) {
            throw new RenderException("recordings.render_unavailable", transient: true, error);
        }
        finally {
            directory.Delete(recursive: true);
        }
    }

    private async Task<long> Combine(RenderPart part, string source, string normalized, string destination,
        CancellationToken ct) {
        await using var combined = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None,
            bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        foreach (var key in part.InputKeys) {
            try {
                await storage.Download(key, source, ct);
            }
            catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound) {
                throw new RenderException("recordings.render_invalid_input", transient: false, error);
            }

            try {
                await MediaProcess.Run(ffmpeg, [
                    "-nostdin", "-hide_banner", "-loglevel", "error", "-y",
                    "-protocol_whitelist", "file", "-threads", "1", "-i", source,
                    "-map", "0:a:0", "-vn", "-ac", "1", "-ar", "48000", "-codec:a", "pcm_s16le",
                    "-f", "s16le", normalized
                ], DecodeTimeout, ct);
            }
            catch (MediaProcessException error) {
                throw new RenderException("recordings.render_invalid_input", transient: false, error);
            }

            await using var fragment = new FileStream(normalized, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
            if (fragment.Length == 0) {
                throw new RenderException("recordings.render_invalid_input", transient: false);
            }
            await fragment.CopyToAsync(combined, ct);
        }
        if (combined.Length == 0) {
            throw new RenderException("recordings.render_invalid_input", transient: false);
        }
        return combined.Length;
    }
}
