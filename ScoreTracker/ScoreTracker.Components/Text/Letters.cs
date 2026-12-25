using System.Globalization;
using System.Text;

namespace ScoreTracker.Components;

internal static class Letters
{
    private const char FirstOfAsia = '\u2e80';
    private const double AsWideAs = 2.5;
    private const int LongestRun = 30;
    private const char MayBreak = '\u200b';

    public static double In(string? words) => words?.Sum(letter => letter < FirstOfAsia ? 1 : AsWideAs) ?? 0;

    public static string WithBreaks(string words)
    {
        if (words.Length < LongestRun) return words;
        var (broken, run) = (new StringBuilder(), 0);
        foreach (var letter in words)
        {
            broken.Append(letter);
            run = char.IsWhiteSpace(letter) ? 0 : run + 1;
            if (run % LongestRun == 0 && run > 0) broken.Append(MayBreak);
        }

        return broken.ToString();
    }

    public static string FirstOf(string words) => StringInfo.GetNextTextElement(words).ToUpper(CultureInfo.InvariantCulture);

    public static string FirstReadableOf(string words) =>
        words.EnumerateRunes().Where(Rune.IsLetterOrDigit).Select(rune => Rune.ToUpperInvariant(rune).ToString()).FirstOrDefault() ?? "?";
}
