using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class BreakthroughShape
{
    private static readonly IReadOnlyList<(double Thrown, double Turn)> BesideTheHole = [(58, 19), (28, 10), (9, 4)];

    private static readonly IReadOnlyList<(double X, double Y, double ToX, double ToY)> Shards =
        [(-36, -92, -20, -108), (-58, 30, -44, 48), (-86, 62, -72, 70), (38, 34, 56, 46), (74, 66, 84, 84)];

    public static YearDrawing Draw(Stage s, int levels, double? shareOfTheYear)
    {
        var (u, width, floor) = (s.U, s.Width, s.Board.Floor);
        var hole = 92 * u;
        var roof = s.Board.By(300, 414, 388);
        var up = roof - s.Board.By(150, 276, 292) * (levels > 2 ? 1.08 : levels > 1 ? 1 : .72);
        var first = s.Board.Shape == ScreenShape.Wide
            ? s.Lead(s.Board.Top - 30 * u, s.Board.SmallLetters * .8)
            : s.Lead();
        var word = Row(s.Main, s.Board.Left, roof - 16 * u,
            s.SizeOf(s.Main, s.Board.Right - s.Board.Left - hole));
        var seam = s.Seam > 0 ? s.Seam : SeamAt(word.Count, shareOfTheYear ?? .55);
        for (var i = 0; i < word.Count; i++)
        {
            var letter = word[i];
            var isLeft = i < seam;
            var away = isLeft ? seam - 1 - i : i - seam;
            letter.StandsUpAt = .06;
            if (!isLeft) letter.X += hole;
            if (away >= BesideTheHole.Count) continue;

            letter.ThrownFrom = BesideTheHole[away].Thrown * u;
            letter.Y -= letter.ThrownFrom;
            letter.Turn = BesideTheHole[away].Turn * (isLeft ? -1 : 1);
        }

        var before = word[seam - 1].End;
        var after = seam < word.Count ? word[seam].X : s.Board.Right;
        var middle = (before + after) / 2 + 2 * u;
        var bolt = middle - (floor - roof) * Slant;
        return new YearDrawing(
        [
            s.Tube(Line(
            [
                new Spot(-20, roof), new Spot(before - 74 * u, roof), new Spot(before - 30 * u, roof - 8 * u),
                new Spot(before - 6 * u, roof - 40 * u)
            ]), Green, 7, roof, takes: .12),
            s.Tube(Line(
            [
                new Spot(width + 20, roof), new Spot(after + 78 * u, roof), new Spot(after + 34 * u, roof - 8 * u),
                new Spot(after + 20 * u, roof - 42 * u)
            ]), Green, 7, right: [roof], takes: .12),
            s.Tube(string.Concat(Shards.Select(shard => Line(
            [
                new Spot(middle + shard.X * u, roof + shard.Y * u), new Spot(middle + shard.ToX * u, roof + shard.ToY * u)
            ]))), Green, 5, from: .4, takes: .14, layers: 8),
            s.Tube(Line([new Spot(-20, floor), .. Rise(bolt, floor, up), new Spot(width + 20, up)]), Gold, 10, floor,
                [up], .1, .6)
        ], [.. first, .. word]);
    }

    private static int SeamAt(int letters, double share)
    {
        return Math.Max(1, (int)Math.Max(Math.Min(3, letters - 1), Math.Min(Math.Max(1, letters - 3), Rounded(letters * share))));
    }
}
