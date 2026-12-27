using System.Text.RegularExpressions;
using ScoreTracker.Web.Components.Recaps.Words;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Set;

public static partial class NameOnAStep
{
    private const int LinesAtMost = 5;
    private const double BetweenWords = .14;
    private const double Hardly = 1e-6;
    private const double SomeAir = .06;
    private const double TwoLinesOnAClosedStep = 25;
    private const double ThreeLinesOnAClosedStep = 34;
    private const double SquareLettersNeed = 1.08;
    private const double PhrasesFill = .7;

    public static string StyleOf(string name, string meaning)
    {
        var wide = RoomForPhrasesOf(meaning);
        return string.Concat(WidthsOf(name).Select((width, i) => Invariant($"--w{i + 1}:{width:0.00};")))
            + $"--l1:{LinesIn(11.4)};--l2:{LinesIn(9)};--l3:{LinesIn(13.6)}";

        int LinesIn(double width)
        {
            return Math.Max(1, (int)Math.Ceiling(wide / width));
        }
    }

    public static string? SizeOnAClosedStep(string name)
    {
        var wide = RoomForPhrasesOf(name);
        return (wide * 2.25 < TwoLinesOnAClosedStep, wide * 2 < TwoLinesOnAClosedStep, wide * 1.7 < ThreeLinesOnAClosedStep) switch
        {
            (true, _, _) => null,
            (_, true, _) => "m",
            (_, _, true) => "l",
            _ => "l xl"
        };
    }

    public static IReadOnlyList<double> WidthsOf(string name)
    {
        var mayEndInAWord = name.Contains(RecapWords.LineMayEnd);
        var words = (mayEndInAWord ? BetweenParts() : BetweenWordsAlone()).Split(name).Where(word => word.Length > 0)
            .Select(word => TitleFace.WidthOf(word) / 100 * (TitleFace.IsInSquareLetters(word) ? SquareLettersNeed : 1)).ToArray();
        var gap = mayEndInAWord ? 0 : BetweenWords;
        var widest = words.Max();
        var lines = words.SelectMany((_, from) => Enumerable.Range(1, words.Length - from)
                .Select(count => words.Skip(from).Take(count).Sum() + gap * (count - 1)))
            .Where(width => width >= widest - Hardly).Order().ToArray();
        return Enumerable.Range(1, LinesAtMost)
            .Select(most => lines.First(width => LinesNeeded(words, gap, width) <= most) + SomeAir).ToArray();
    }

    private static double RoomForPhrasesOf(string text)
    {
        return TextFace.RoomFor(text) / (TitleFace.IsInSquareLetters(text) ? PhrasesFill : 1);
    }

    private static int LinesNeeded(IEnumerable<double> words, double gap, double width)
    {
        var (lines, used) = (1, 0d);
        foreach (var word in words)
            if (used > 0 && used + gap + word > width + Hardly) (lines, used) = (lines + 1, word);
            else used += (used > 0 ? gap : 0) + word;
        return lines;
    }

    [GeneratedRegex(@"[\s\u200b]+", RegexOptions.None, 10_000)]
    private static partial Regex BetweenParts();

    [GeneratedRegex(@"\s+", RegexOptions.None, 10_000)]
    private static partial Regex BetweenWordsAlone();
}
