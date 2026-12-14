using Teremok.SharedCore.errs;

namespace Teremok.SharedCore.audio;

public sealed record DurationRange(double MinSeconds, double MaxSeconds);

public static class RecordingDuration
{
    public static ErrOr<DurationRange> ForWordCount(int words) {
        if (words <= 0) {
            return new Err("validation.required", ErrCategory.Validation, "text");
        }
        if (words > 1200) {
            return new Err("content.fragment_too_long", ErrCategory.Validation, "text");
        }
        return new DurationRange(Math.Max(0.1, words / 25d), Math.Min(240, Math.Max(8, words * 1.5 + 5)));
    }
}
