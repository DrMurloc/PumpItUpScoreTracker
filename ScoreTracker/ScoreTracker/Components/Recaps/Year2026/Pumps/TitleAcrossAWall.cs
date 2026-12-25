using ScoreTracker.Web.Components.Recaps.Words;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Pumps;

public sealed record TitleAcrossAWall(string Text, string Style)
{
    private const double Usual = 75;
    private const double Narrowest = 62;
    private const double Widest = 110;

    public static TitleAcrossAWall Of(string text, double upright, double flat, double wide)
    {
        var isSquare = TitleFace.IsInSquareLetters(text);
        var letters = isSquare ? InSquares(text) : TitleFace.WidthOf(text) / 100;
        return new TitleAcrossAWall(text, string.Join(';', new[] { ("p", upright), ("f", flat), ("w", wide) }.Select(room =>
        {
            var stretch = isSquare ? Usual : StretchedTo(room.Item2 / letters);
            return Invariant($"--s{room.Item1}:{stretch:0.0}%;--e{room.Item1}:{letters * WidthAt(stretch):0.00}");
        })));
    }

    public static IReadOnlyList<string> InTwoEvenLines(string title)
    {
        var gap = title.Contains(RecapWords.LineMayEnd) ? RecapWords.LineMayEnd : ' ';
        var words = title.Split(gap);
        var between = gap == ' ' ? " " : string.Empty;
        return Enumerable.Range(0, words.Length)
            .Select(first => new[] { string.Join(between, words[..first]), string.Join(between, words[first..]) })
            .MinBy(lines => lines.Max(Length))!.Where(line => line.Length > 0).ToArray();
    }

    private static double Length(string text)
    {
        return TitleFace.IsInSquareLetters(text) ? InSquares(text) : TitleFace.WidthOf(text) / 100;
    }

    private static double InSquares(string text)
    {
        return text.Sum(letter => TitleFace.IsInSquareLetters(letter.ToString()) ? 1 : TitleFace.WidthOf(letter.ToString()) / 100);
    }

    private static double WidthAt(double stretch)
    {
        return stretch switch
        {
            <= Usual => 1 - (Usual - stretch) * .0058,
            <= 100 => 1 + (stretch - Usual) * .024,
            _ => 1.6 + (stretch - 100) * .01
        };
    }

    private static double StretchedTo(double times)
    {
        return Math.Clamp(times switch
        {
            <= 1 => Usual - (1 - times) / .0058,
            <= 1.6 => Usual + (times - 1) / .024,
            _ => 100 + (times - 1.6) / .01
        }, Narrowest, Widest);
    }
}
