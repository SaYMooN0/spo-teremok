using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Teremok.SharedCore.work;

public static partial class WorkWords
{
    // Stage directions are visible to the reader but are not spoken.
    [GeneratedRegex(@"\[[^\[\]]*\]")]
    private static partial Regex StageDirections();

    public static int Count(string text) {
        if (text.Contains('[')) { text = StageDirections().Replace(text, " "); }
        var count = 0;
        var inWord = false;
        var afterJoiner = false;
        foreach (var rune in text.EnumerateRunes()) {
            var joiner = rune.Value is '-' or '‐' or '‑' or '\'' or '’' or 'ʼ';
            if (!joiner && (Rune.IsLetterOrDigit(rune) || Rune.IsNumber(rune))) {
                if (!inWord) { count++; }
                inWord = true;
                afterJoiner = false;
            }
            else if (inWord && !afterJoiner && joiner) {
                afterJoiner = true;
            }
            else if (inWord && !afterJoiner && Rune.GetUnicodeCategory(rune) is
                UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark) {
                // A combining mark continues the current word.
            }
            else {
                inWord = false;
                afterJoiner = false;
            }
        }
        return count;
    }
}
