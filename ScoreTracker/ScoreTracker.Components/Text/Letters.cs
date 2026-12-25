using System.Globalization;
using System.Text;

namespace ScoreTracker.Components;

internal static class Letters
{
    private const char FirstOfAsia = '\u2e80';
    private const double AsWideAs = 2.5;

    public static double In(string? words) => words?.Sum(letter => letter < FirstOfAsia ? 1 : AsWideAs) ?? 0;

    public static string FirstOf(string words) => StringInfo.GetNextTextElement(words).ToUpper(CultureInfo.InvariantCulture);

    public static string FirstReadableOf(string words) =>
        words.EnumerateRunes().Where(Rune.IsLetterOrDigit).Select(rune => Rune.ToUpperInvariant(rune).ToString()).FirstOrDefault() ?? "?";
}
