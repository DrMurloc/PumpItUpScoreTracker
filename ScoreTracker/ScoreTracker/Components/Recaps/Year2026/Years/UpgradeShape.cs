using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class UpgradeShape
{
    private const int FewestRematches = 10;
    private const int MostTurns = 17;
    private const double AWholeStep = 15_000;

    private static readonly IReadOnlyList<int> AnyRematches =
        [6_000, 8_000, -4_000, 6_000, 6_000, -6_000, 8_000, 6_000, 8_000, -4_000, 6_000, 8_000];

    public static YearDrawing Draw(Stage s, IReadOnlyList<int> pointsGained)
    {
        var u = s.U;
        var floor = s.Board.Floor - 14 * u;
        var isWide = s.Board.Shape == ScreenShape.Wide;
        var words = isWide ? s.Words : s.Main;
        var first = isWide ? [] : s.Lead();
        var margin = isWide ? 0 : 8 * u;
        var room = s.Board.Right - s.Board.Left - margin;
        var size = s.SizeOf(words, room, isWide ? 270 : null);
        var word = Row(words, s.Board.Left + margin, floor - 16 * u, size);

        var start = new Spot(-20, floor - 42 * u - size * .72);
        var goal = new Spot(s.Width - 52 * u, 58 * u);
        var way = Way(pointsGained.Count >= FewestRematches ? pointsGained : AnyRematches, start, goal)
            .Select(spot => spot.X < End(first, -99) + 14 * u
                ? new Spot(spot.X, Math.Max(spot.Y, s.Board.Top + 12 * u))
                : spot).ToArray();
        var direction = Math.Atan2(goal.Y - start.Y, (goal.X - start.X) * .62);
        return new YearDrawing(
        [
            s.Tube($"M-20 {N(floor)}H{N(s.Width + 20)}", Green, 7, floor, [floor], takes: .2),
            s.Tube(Line(way), Gold, 10, start.Y, from: .14, takes: .6),
            s.Tube(Line([Wing(.62), way[^1], Wing(-.62)]), Gold, 10, from: .7, takes: .1)
        ], [.. first, .. StandUp(word, .02, .16)]);

        Spot Wing(double turn)
        {
            return new Spot(way[^1].X - Math.Cos(direction + turn) * 58 * u, way[^1].Y - Math.Sin(direction + turn) * 58 * u);
        }
    }

    private static IEnumerable<Spot> Way(IReadOnlyList<int> pointsGained, Spot start, Spot goal)
    {
        var turns = Math.Min(MostTurns, pointsGained.Count);
        var soFar = new List<double> { 0 };
        foreach (var points in pointsGained)
            soFar.Add(soFar[^1] + Math.Sign(points) * Math.Sqrt(Math.Min(1, Math.Abs(points) / AWholeStep)));
        return Enumerable.Range(0, turns + 1).Select(i =>
        {
            var share = soFar[(int)Rounded((double)i * pointsGained.Count / turns)] / Math.Max(1, soFar[^1]);
            return new Spot(start.X + (goal.X - start.X) * i / turns, start.Y + (goal.Y - start.Y) * Math.Clamp(share, -.1, 1));
        });
    }
}
