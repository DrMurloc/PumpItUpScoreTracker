using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record LongestBar(int Count, bool StandsAlone)
{
    private const double WidthOfADigit = .49;
    private const double WidthOfAMark = .22;
    private const double ALittleRoom = .04;
    private const int WithoutAMark = 999;

    public static LongestBar Among(IEnumerable<int> counts)
    {
        var all = counts.ToArray();
        return new LongestBar(all.Max(), all.Length > 1 && all.Count(count => count == all.Max()) == 1);
    }

    public string RoomForItsNumber => Invariant(
        $"{Invariant($"{Count}").Length * WidthOfADigit + (Count > WithoutAMark ? WidthOfAMark : 0) + ALittleRoom:0.00}em");

    public bool Is(int count)
    {
        return StandsAlone && count == Count;
    }

    public string Beside(int count)
    {
        return Invariant($"{100d * count / Count:0.0}%");
    }
}
