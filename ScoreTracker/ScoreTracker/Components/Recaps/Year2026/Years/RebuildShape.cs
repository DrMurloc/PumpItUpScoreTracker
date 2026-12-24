using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class RebuildShape
{
    private const int Steps = 6;

    public static YearDrawing Draw(Stage s, IReadOnlyList<SoFar> wonBack)
    {
        var (u, top, floor) = (s.U, s.Board.Top, s.Board.Floor);
        var first = s.Lead();
        var (bend, foot) = s.FallAfter(first);
        var x = foot + 31 * u;
        var word = Row(s.Main, x, floor - 16 * u, s.SizeOf(s.Main, s.Board.Right - x));
        var steps = WithStepsBehind(word, Steps, 62 * u, s.Width);
        var tenths = Grown(wonBack, steps.Count).Select(share => (int)Rounded(share * 10)).ToArray();
        var up = tenths.Select(tenth => tenth * 12 * u).ToArray();
        var stairs = new List<Spot> { new(foot, floor) };
        for (var i = 0; i < steps.Count; i++)
        {
            steps[i].Y -= up[i];
            if (i > 0 && tenths[i] != tenths[i - 1]) stairs.AddRange(Rise(steps[i].X - 3 * u, floor - up[i - 1], floor - up[i]));
        }

        var end = floor - up[^1];
        stairs.Add(new Spot(s.Width + 20, end));
        return new YearDrawing(
        [
            s.Tube(Line([new Spot(-20, top), new Spot(bend, top), new Spot(foot, floor)]), Green, 7, top, takes: .27),
            s.Tube(Line(stairs), Gold, 10, right: [end], from: .27, takes: .44)
        ], [.. first, .. StandUp(word, .27, .44)]);
    }
}
