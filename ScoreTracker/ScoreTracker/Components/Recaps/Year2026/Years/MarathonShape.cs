using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class MarathonShape
{
    private const int FewestDays = 10;
    private const double ADash = .72;

    public static YearDrawing Draw(Stage s, IReadOnlyList<DateOnly> played)
    {
        var (u, width) = (s.U, s.Width);
        var isWide = s.Board.Shape == ScreenShape.Wide;
        var top = isWide ? 180 : s.Board.Top;
        var first = s.Lead(top, isWide ? 156 : s.Board.SmallLetters);
        var radius = (isWide ? 34 : 44) * u;
        var left = s.Board.Left + radius - 8 * u;
        var right = width - 26 * u - radius;
        var last = s.Board.Floor + 14 * u;
        var under = last - 2 * radius;
        var word = Row(s.Main, s.Board.Left + 14 * u, under - 16 * u,
            Math.Min(s.SizeOf(s.Main, right - s.Board.Left + 6 * u), (under - top - 32 * u) / .74));
        var gap = (isWide ? 58 : 76) * u;
        var high = top - (isWide ? 108 : 158) * u;
        double[] lanes = s.Board.Shape == ScreenShape.Tall ? [top, top + 60, top + 120, under] : [top, under];

        var road = $"M{N(width + 20)} {N(high)}"
                   + Bend(Math.Max(End(first, s.Board.Left) + 70 * u, s.PastTheWords) + gap / 2, high, high + gap, -1)
                   + $"H{N(width + 20)}M-20 {N(top)}"
                   + string.Concat(lanes.Skip(1).Select((y, i) => i % 2 == 0
                       ? Bend(right - 16 * u, lanes[i], y, 1)
                       : Bend(left + 16 * u, lanes[i], y, -1)))
                   + Bend(left, under, last, -1) + $"H{N(width + 20)}";
        var days = played.Count >= FewestDays
            ? played.Select(day => day.DayNumber).ToArray()
            : Enumerable.Range(0, 80).ToArray();
        return new YearDrawing(
        [
            s.Tube(road, Gold, 11, top, [high, high + gap, last], takes: .8) with { IsARoad = true },
            new Dashes(road, 4 * u)
            {
                Days = days[^1] - days[0] + 1,
                Pattern = string.Join(' ', days.Select((day, i) =>
                    FormattableString.Invariant($"{ADash} {(i < days.Length - 1 ? days[i + 1] - day - ADash : 9):0.###}")))
            }
        ], [.. StandUp(first, .18, .06), .. StandUp(word, .4, .24)]);

        string Bend(double x, double from, double to, int way)
        {
            var turn = Math.Min((to - from) / 2, 60 * u);
            return $"H{N(x)}{Arc(x + way * turn, from + turn)}V{N(to - turn)}{Arc(x, to)}";

            string Arc(double toX, double toY)
            {
                return $"A{N(turn)} {N(turn)} 0 0 {(way > 0 ? 1 : 0)} {At(toX, toY)}";
            }
        }
    }
}
