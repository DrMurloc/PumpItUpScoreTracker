using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleGraphs
{
    private const int AWeek = 7;
    private static readonly DateOnly LateJuly = new(2026, 7, 29);
    private static readonly double[] ByTheDay = [0, 0, 0, .35, .35, .8, .8];

    public static readonly Axis Weeks = new() { Days = Days(LateJuly, 13, AWeek), Name = "Week" };
    public static readonly Axis WeeksSinceMidJuly = new() { Days = Days(new DateOnly(2026, 7, 15), 15, AWeek), Name = "Week" };
    public static readonly Axis EveryDay = new() { Days = Days(LateJuly, 85, 1), Name = "Day" };
    public static readonly Axis LastWeek = new() { Days = [new DateOnly(2026, 10, 21)], Name = "Week" };
    public static readonly Axis Pumbility = new(17_200, 17_800) { Write = Written.Cents };
    public static readonly Axis Places = new(740, 820) { Write = Written.Place, Flip = true };
    public static readonly Axis SinglesLevels = new(21.6, 21.9) { Write = Written.Level };
    public static readonly Axis DoublesLevels = new(22.1, 22.4) { Write = Written.Level };
    public static readonly Axis Charts = new() { Name = "Charts" };

    public static readonly IReadOnlyList<GraphLine> YourPumbility = [new("PUMBILITY", [17340.12, 17362.48, 17362.48, 17441.37, 17503.94, 17503.94, 17503.94, 17510.24, 17524.9, 17548.24, 17558.06, 17654.37, 17737.55])];
    public static readonly IReadOnlyList<GraphLine> YourPlace = [new("Place", [809, 806, 803, 806, 801, 798, 799, 793, 787, 790, 781, 774, 765, 758, 754])];

    public static readonly IReadOnlyList<GraphLine> SinglesLevel =
    [
        new("Phoenix 2", [21.66, 21.66, 21.68, 21.69, 21.69, 21.72, 21.73, 21.73, 21.76, 21.77, 21.78, 21.78, 21.8], Color: "chart-singles"),
        new("Phoenix", [21.73, 21.73, 21.73, 21.75, 21.75, 21.75, 21.75, 21.75, 21.75, 21.75, 21.75, 21.75, 21.75], LineLook.Dashed, "mix-ink-muted")
    ];

    public static readonly IReadOnlyList<GraphLine> DoublesLevel =
    [
        new("Phoenix 2", [22.17, 22.17, 22.18, 22.2, 22.2, 22.21, 22.23, 22.24, 22.24, 22.25, 22.26, 22.27, 22.3], Color: "chart-doubles"),
        new("Phoenix", [22.27, 22.27, 22.27, 22.27, 22.27, 22.28, 22.28, 22.28, 22.28, 22.28, 22.28, 22.28, 22.28], LineLook.Dashed, "mix-ink-muted")
    ];

    public static readonly IReadOnlyList<double?> Steady = [17340.12, 17362.48, 17362.48, 17398.71, 17431.06, 17478.93, 17512.3, 17512.3, 17566.84, 17601.22, 17655.47, 17701.2, 17737.55];
    public static readonly IReadOnlyList<double?> WithThreeWeeksMissing = Steady.Select((week, at) => at is > 4 and < 8 ? null : week).ToArray();
    public static readonly IReadOnlyList<double?> StraightAcross = [.. Steady.Take(5), 17465.01, 17498.95, 17532.9, .. Steady.Skip(8)];
    public static readonly IReadOnlyList<double?> DayByDay = Enumerable.Range(0, 85).Select(day => OnThe(day)).ToArray();

    private static double? OnThe(int day)
    {
        var (from, to) = (Steady[day / AWeek]!.Value, Steady[Math.Min(day / AWeek + 1, Steady.Count - 1)]!.Value);
        return Math.Round(from + (to - from) * ByTheDay[day % AWeek], 2);
    }

    private static DateOnly[] Days(DateOnly first, int count, int every) => Enumerable.Range(0, count).Select(at => first.AddDays(at * every)).ToArray();
}
