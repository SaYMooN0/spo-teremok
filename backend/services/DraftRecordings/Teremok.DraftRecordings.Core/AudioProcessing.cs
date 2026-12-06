using Teremok.SharedCore.audio;
using Teremok.SharedCore.errs;

namespace Teremok.DraftRecordings.Core;

public interface ITakeAudioProcessor
{
    Task<ErrOr<long>> Convert(string inputPath, string outputPath, AudioFormat format, DurationRange range, CancellationToken ct);
}
