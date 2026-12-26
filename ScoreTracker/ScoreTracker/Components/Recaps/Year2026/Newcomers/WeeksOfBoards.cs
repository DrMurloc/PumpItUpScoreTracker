using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Newcomers;

public static class WeeksOfBoards
{
    public static string PileOf(int slips, int week, bool isTheShade)
    {
        return string.Concat(Enumerable.Range(0, slips).Select(slip =>
        {
            var left = 4 + Math.Sin(slip * 7.3 + week * 3.1) * 1.5;
            return isTheShade ? Slip(left - 1.4, slip * 10 + 6, 3.2, 1) : Slip(left, slip * 10 + 1, 5, 1.4);
        }));
    }

    public static IReadOnlySet<int> ThatFit(int weeks, double room, double each, double gap)
    {
        var drawn = Math.Max(1, Math.Min(weeks, (int)Math.Floor((room + gap) / (each + gap))));
        return Enumerable.Range(0, drawn)
            .Select(i => drawn == 1 ? weeks - 1 : (int)Math.Floor(i / (drawn - 1d) * (weeks - 1) + .5)).ToHashSet();
    }

    private static string Slip(double left, int top, double high, double slant)
    {
        return Invariant($"M{left:0.0} {top}h95l-{slant} {high}h-95z");
    }
}
