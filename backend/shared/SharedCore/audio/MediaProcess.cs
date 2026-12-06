using System.Diagnostics;

namespace Teremok.SharedCore.audio;

public sealed class MediaProcessException(string executable, int exitCode)
    : Exception($"{executable} exited with code {exitCode}.");

public static class MediaProcess
{
    public static async Task<string> Run(string executable, IEnumerable<string> arguments,
        TimeSpan timeout, CancellationToken ct) {
        using var process = new Process {
            StartInfo = new ProcessStartInfo(executable) {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        foreach (var argument in arguments) { process.StartInfo.ArgumentList.Add(argument); }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(timeout);
        process.Start();
        var output = process.StandardOutput.ReadToEndAsync(deadline.Token);
        var drain = process.StandardError.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
        try {
            await process.WaitForExitAsync(deadline.Token);
            await drain;
            var result = await output;
            return process.ExitCode == 0 ? result : throw new MediaProcessException(executable, process.ExitCode);
        }
        catch (OperationCanceledException) {
            if (!process.HasExited) {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) when (process.HasExited) { }
                await process.WaitForExitAsync(CancellationToken.None);
            }
            try { await Task.WhenAll(output, drain); }
            catch (OperationCanceledException) { }
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException($"{executable} exceeded its execution timeout.");
        }
    }
}
