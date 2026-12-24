using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Cards;

public sealed record CardTitle(IReadOnlyList<string> Lines, string Class, string Style)
{
    private const double BetweenWords = .2;
    private const double ShortLastLine = 1.8;
    private const double LongEnoughOnOtherScreens = 1.45;

    private static readonly IReadOnlyList<(double Sign, double Room, double Letters)> Screens =
        [(17.6, 36.6, 13), (28.6, 72.2, 20), (36, 67.8, 24)];

    public static CardTitle Of(string name, Sign sign, bool isEnglish)
    {
        var lines = LinesOf(name);
        var last = lines[^1];
        var width = WidthOf(last);
        var isShort = lines.Count > 1 && width < ShortLastLine;
        var isSquare = TitleFace.IsInSquareLetters(last[^1]);
        var signWidth = Math.Round(sign.Width / sign.LongerSide, 3);
        var high = HighestOfTheLast(last[^1], isEnglish ? 3 : LettersUnder(last, signWidth));
        var place = lines.Count < 2 ? "one" : !isShort ? "on" : width > LongEnoughOnOtherScreens ? "by some" : "by";
        var deep = string.Concat(last).Any("fgjpqyQç".Contains) ? .2 : isSquare ? .13 : 0;
        return new CardTitle(lines.Select(line => string.Join(' ', line)).ToArray(),
            place + (isSquare ? " full" : null) + (string.Concat(lines[0]).Any(c => c is >= 'À' and <= 'Ý') ? " hat" : null),
            Invariant($"--rest:{(isShort ? -.04 : high)};--on:{high};--mw:{signWidth:0.000};--deep:{deep};")
            + Invariant($"--first:{(lines.Count > 1 ? InWideLetters(WidthOf(lines[0])) : .01):0.00};--last:{InWideLetters(width):0.00}"));
    }

    public static double WidthOf(IEnumerable<string> words)
    {
        return TitleFace.WidthOf(words, BetweenWords);
    }

    private static double InWideLetters(double width)
    {
        return width * 1.29 + .24;
    }

    private static IReadOnlyList<IReadOnlyList<string>> LinesOf(string name)
    {
        var words = name.Split([' ', '\u00a0', RecapWords.LineMayEnd], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2) return [words];

        var isOneWord = name.Contains(RecapWords.LineMayEnd);
        return Enumerable.Range(1, words.Length - 1)
            .Select(first => new[] { Glued(words[..first], isOneWord), Glued(words[first..], isOneWord) })
            .OrderByDescending(two => Math.Min(43 / WidthOf(two[0]), 68 / WidthOf(two[1]))).First();
    }

    private static string[] Glued(string[] words, bool isOneWord)
    {
        return isOneWord ? [string.Concat(words)] : words;
    }

    private static int LettersUnder(IReadOnlyList<string> line, double signWidth)
    {
        var width = WidthOf(line);
        var most = Screens.Max(screen => screen.Sign * signWidth / Math.Min(screen.Letters, screen.Room / width)) * .92;
        var letters = 0;
        var covered = 0d;
        foreach (var letter in line[^1].Reverse().TakeWhile(_ => covered <= most))
        {
            covered += TitleFace.WidthOf(letter.ToString()) / 100;
            letters++;
        }

        return Math.Max(3, letters);
    }

    private static double HighestOfTheLast(string word, int letters)
    {
        return word.TakeLast(letters).Max(HeightOf);
    }

    private static double HeightOf(char letter)
    {
        if (TitleFace.IsInSquareLetters(letter.ToString())) return .95;

        return letter switch
        {
            'b' or 'd' or 'f' or 'h' or 'i' or 'j' or 'k' or 'l' => .72,
            't' => .64,
            >= 'a' and <= 'z' => .5,
            _ => .67
        };
    }
}
