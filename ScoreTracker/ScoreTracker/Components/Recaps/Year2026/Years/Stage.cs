using System.Text.RegularExpressions;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public sealed partial class Stage
{
    public const string Gold = "gold";
    public const string Green = "acid";
    private const double BetweenWords = 28;
    private const double LeanOfTheLast = 22;
    private const double Beyond = 1_700;
    private const double PastTheEdge = 20;
    private const double BetweenWordsOfATitle = .22;

    public Stage(Board board, string name, string yourYear)
    {
        Board = board;
        YourYear = yourYear;
        var parts = BetweenTheWords().Split(name).Where(part => part.Length > 0).ToArray();
        Words = parts.Select(RecapWords.WithoutMarks).ToArray();
        var standsAlone = Words.Count > 1 && Words[0].EnumerateRunes().Count() <= 4
                                          && !TitleFace.IsInSquareLetters(Words[0]);
        First = Words.Take(standsAlone ? 1 : 0).ToArray();
        Main = Words.Skip(standsAlone ? 1 : 0).ToArray();
        var before = Main.SkipLast(1).Sum(word => TitleFace.LettersOf(word).Count);
        Seam = before + Math.Max(0, parts[^1].IndexOfAny([RecapWords.WordMayBreak, RecapWords.LineMayEnd]));
    }

    public Board Board { get; }

    public string YourYear { get; }

    public IReadOnlyList<string> Words { get; }

    public IReadOnlyList<string> First { get; }

    public IReadOnlyList<string> Main { get; }

    public int Seam { get; }

    public double U => Board.Unit;

    public double Width => Board.Width;

    public double PastTheWords => First.Count > 0 || Board.Shape == ScreenShape.Wide
        ? 0
        : Board.Left + TitleFace.WidthOf(YourYear.Split(' ', '\u00a0'), BetweenWordsOfATitle) * Board.By(28, 32, 0) + 16 * U;

    public static double WidthOf(IReadOnlyList<string> words)
    {
        if (words.Count == 0) return 0;

        return words.Sum(word => TitleFace.WidthOf(word) + BetweenWords)
            + (TitleFace.IsInSquareLetters(words[^1]) ? LeanOfTheLast : 0) - BetweenWords;
    }

    public double SizeOf(IReadOnlyList<string> words, double room, double? biggest = null)
    {
        return Math.Min(biggest ?? Board.BiggestLetters, room * 100 / WidthOf(words));
    }

    public static List<StandingLetter> Row(IEnumerable<string> words, double x, double y, double size)
    {
        var row = new List<StandingLetter>();
        foreach (var word in words)
        {
            row.AddRange(TitleFace.LettersOf(word).Select(letter =>
                new StandingLetter(letter.Text, x + letter.X * size / 100, y, letter.Width * size / 100, size, letter.IsForeign)));
            x += (TitleFace.WidthOf(word) + BetweenWords) * size / 100;
        }

        return row;
    }

    public List<StandingLetter> Lead(double? level = null, double? size = null)
    {
        return Row(First, Board.Left, (level ?? Board.Top) - 16 * U, size ?? Board.SmallLetters);
    }

    public (double Bend, double Foot) FallAfter(IReadOnlyList<StandingLetter> first)
    {
        var bend = End(first, Board.Left + 100 * U) + 5 * U;
        return (bend, bend - Slant * (Board.Floor - Board.Top));
    }

    public Tube Tube(string path, string color, double width, double? left = null, IReadOnlyList<double>? right = null,
        double from = 0, double takes = .5, int? layers = null)
    {
        var beyond = (left is { } y ? $"M-{Beyond} {N(y)}H-{PastTheEdge}" : string.Empty)
                     + string.Concat((right ?? Array.Empty<double>())
                         .Select(height => $"M{N(Width + PastTheEdge)} {N(height)}H{N(Width + Beyond)}"));
        var thick = width * U;
        return new Tube(path, color, thick, layers ?? (thick > 6 ? 18 : 10), beyond, from, takes);
    }

    public DarkTube Dark(string path)
    {
        return new DarkTube(path, 7 * U);
    }

    public static List<StandingLetter> StandUp(List<StandingLetter> row, double from, double takes)
    {
        if (row.Count == 0) return row;

        var (first, last) = (row[0].X, End(row, 1));
        foreach (var letter in row) letter.StandsUpAt = from + takes * (letter.X - first) / (last - first);
        return row;
    }

    public static List<StandingLetter> Ride(List<StandingLetter> row, Func<double, (double Height, double Slope)> way,
        double above, double lean)
    {
        var push = 0d;
        for (var i = 0; i < row.Count; i++)
        {
            var letter = row[i];
            var turn = Degrees(way(letter.X + push + letter.Width / 2).Slope) * lean;
            var more = i > 0 ? row[i - 1].Turn - turn : 0;
            push += letter.Size * (more > 0 ? more * .0062 : -more * .001);
            letter.X += push;
            letter.Turn = turn;
            letter.Y = way(letter.X + letter.Width / 2).Height - above;
        }

        return row;
    }

    public static List<StandingLetter> Within(Func<double, List<StandingLetter>> putUp, double size, double limit)
    {
        var row = putUp(size);
        for (var i = 0; i < 3 && End(row, 0) > limit; i++)
        {
            size *= (limit - row[0].X) / (End(row, 0) - row[0].X);
            row = putUp(size);
        }

        return row;
    }

    public static List<StandingLetter> WithStepsBehind(IReadOnlyList<StandingLetter> row, int steps, double width,
        double limit)
    {
        var all = row.ToList();
        for (var x = End(row, 0) + width * .3; all.Count < steps && x + width * .6 < limit; x += width)
            all.Add(new StandingLetter(string.Empty, x, 0, width, 0));
        return all;
    }

    public static double[] Grown(IReadOnlyList<SoFar> counts, int moments)
    {
        if (counts.Count <= 2) return Enumerable.Range(0, moments).Select(i => i / Math.Max(1, moments - 1d)).ToArray();

        var (first, last) = (counts[0].Day.DayNumber, counts[^1].Day.DayNumber);
        return Enumerable.Range(0, moments).Select(i =>
        {
            var day = first + (last - first) * i / (moments - 1d);
            return i == 0 ? 0 : (double)(counts.LastOrDefault(c => c.Day.DayNumber <= day)?.Count ?? 0) / counts[^1].Count;
        }).ToArray();
    }

    [GeneratedRegex(@"\s+|(?<=^\p{L}{1,2}’)", RegexOptions.None, 10_000)]
    private static partial Regex BetweenTheWords();
}
