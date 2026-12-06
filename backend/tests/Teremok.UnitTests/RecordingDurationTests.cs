using Teremok.SharedCore.audio;
using Teremok.SharedCore.errs;

namespace Teremok.UnitTests;

public sealed class RecordingDurationTests
{
    [Theory]
    [InlineData(1, 0.5, 8)]
    [InlineData(5, 1, 12.5)]
    [InlineData(157, 31.4, 240)]
    [InlineData(1200, 240, 240)]
    public void ValidWordCountsProduceBoundedDurationRanges(int words, double min, double max) =>
        Assert.Equal(new DurationRange(min, max), RecordingDuration.ForWordCount(words).AsSuccess());

    [Theory]
    [InlineData(-1, "validation.required")]
    [InlineData(0, "validation.required")]
    [InlineData(1201, "content.fragment_too_long")]
    public void RejectsEmptyAndUnrecordablyLongFragments(int words, string code) {
        Assert.True(RecordingDuration.ForWordCount(words).IsErr(out var error));
        Assert.Equal((code, ErrCategory.Validation, "text"), (error.Code, error.Category, error.Field));
    }
}
