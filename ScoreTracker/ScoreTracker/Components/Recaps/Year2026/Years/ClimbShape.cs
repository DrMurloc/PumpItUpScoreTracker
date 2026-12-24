using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class ClimbShape
{
    public static YearDrawing Draw(Stage s, int from, int to, IReadOnlyList<HardestOfADay> byDay)
    {
        var (u, floor) = (s.U, s.Board.Floor);
        var levels = Math.Max(1, to - from);
        var step = s.Board.By(262, 330, 276) / levels;
        var first = s.Lead(floor);
        var x = End(first, s.Board.Left + 40 * u) + 22 * u;
        var word = Row(s.Main, x, 0, s.SizeOf(s.Main, s.Board.Right - x));
        var steps = WithStepsBehind(word, levels + 1, 84 * u, s.Width);
        var reached = byDay.Count > 2
            ? AsTheyWere(byDay, from, to, steps.Count)
            : steps.Select((_, i) => (int)Rounded((i + 1d) * levels / steps.Count)).ToArray();
        var stairs = new List<Spot> { new(-20, floor) };
        var now = 0;
        for (var i = 0; i < steps.Count; i++)
        {
            steps[i].Y = floor - reached[i] * step - 16 * u;
            if (reached[i] == now) continue;

            stairs.AddRange(Rise(steps[i].X - 7 * u, floor - now * step, floor - reached[i] * step));
            now = reached[i];
        }

        var top = floor - now * step;
        stairs.Add(new Spot(s.Width + 20, top));
        return new YearDrawing([s.Tube(Line(stairs), Gold, 10, floor, [top], takes: .66)],
            [.. StandUp(first, .02, .12), .. StandUp(word, .16, .4)]);
    }

    private static int[] AsTheyWere(IReadOnlyList<HardestOfADay> byDay, int from, int to, int steps)
    {
        var (start, end) = (byDay[0].Day.DayNumber, byDay[^1].Day.DayNumber);
        var reached = new int[steps];
        var best = from;
        var last = -1;
        foreach (var hardest in byDay)
        {
            if (hardest.Level <= best) continue;

            best = Math.Min(hardest.Level, to);
            var share = (double)(hardest.Day.DayNumber - start) / (end - start);
            last = Math.Min(steps - 1, Math.Max(last + 1, (int)Math.Floor(share * steps)));
            Array.Fill(reached, best - from, last, steps - last);
        }

        return reached;
    }
}
