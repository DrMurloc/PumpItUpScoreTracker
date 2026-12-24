using ScoreTracker.Web.Components.Recaps.Parts;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class Strokes
{
    public static readonly double Slant = Math.Tan(12 * Math.PI / 180);

    public static string At(double x, double y)
    {
        return Invariant($"{x:0.#} {y:0.#}");
    }

    public static string At(Spot spot)
    {
        return At(spot.X, spot.Y);
    }

    public static string N(double number)
    {
        return Invariant($"{number:0.#}");
    }

    public static string Line(IEnumerable<Spot> spots)
    {
        return "M" + string.Join('L', spots.Select(At));
    }

    public static string Curve(IReadOnlyList<Spot> spots)
    {
        return "M" + At(spots[0]) + string.Concat(spots.Skip(1).Select((to, i) =>
        {
            var before = spots[Math.Max(0, i - 1)];
            var from = spots[i];
            var after = spots[Math.Min(spots.Count - 1, i + 2)];
            return $"C{At(from.X + (to.X - before.X) / 6, from.Y + (to.Y - before.Y) / 6)} "
                   + $"{At(to.X - (after.X - from.X) / 6, to.Y - (after.Y - from.Y) / 6)} {At(to)}";
        }));
    }

    public static Spot[] Rise(double x, double from, double to)
    {
        return [new Spot(x, from), new Spot(x + (from - to) * Slant, to)];
    }

    public static double Degrees(double slope)
    {
        return Math.Atan(slope) * 180 / Math.PI;
    }

    public static double Rounded(double number)
    {
        return Math.Floor(number + .5);
    }

    public static double End(IReadOnlyList<StandingLetter> row, double otherwise)
    {
        return row.Count > 0 ? row[^1].End : otherwise;
    }
}
