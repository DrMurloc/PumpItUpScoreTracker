namespace ScoreTracker.EventCompetition.Contracts;

public static class MoMSections
{
    public const int MinutesPerSection = 20;
    public const int LastSection = 5;

    [ExcludeFromCodeCoverage]
    public sealed record MoMSection(int Index, int FromMinute, int? ToMinute, IReadOnlyList<MoMTimedChart> Charts);

    public static int Index(TimeSpan startsAt)
    {
        return Math.Min(LastSection, Math.Max(0, (int)Math.Floor(startsAt.TotalMinutes / MinutesPerSection)));
    }

    public static IReadOnlyList<MoMSection> Group(IReadOnlyList<MoMTimedChart> charts)
    {
        return charts
            .GroupBy(c => Index(c.StartsAt))
            .OrderBy(g => g.Key)
            .Select(g => new MoMSection(g.Key, g.Key * MinutesPerSection,
                g.Key == LastSection ? null : g.Key * MinutesPerSection + MinutesPerSection,
                g.OrderBy(c => c.StartsAt).ToArray()))
            .ToArray();
    }
}
