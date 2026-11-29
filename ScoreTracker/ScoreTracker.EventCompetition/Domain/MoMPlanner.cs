namespace ScoreTracker.EventCompetition.Domain;

internal sealed record MoMPlanChart(Guid ChartId, int Level, TimeSpan Duration, int Points)
{
    public double PointsPerSecond => Duration <= TimeSpan.Zero ? 0 : Points / Duration.TotalSeconds;
}

internal sealed record MoMPlan(IReadOnlyList<Guid> Set, Guid? ClosingChartId);

internal static class MoMPlanner
{
    public const int NoLevelCap = 99;

    public static MoMPlan Solve(IReadOnlyList<MoMPlanChart> pool, TimeSpan window, TimeSpan restPerChart,
        int levelCap = NoLevelCap)
    {
        var eligible = pool.Where(c => c.Points > 0 && c.Level <= levelCap && c.Duration > TimeSpan.Zero)
            .OrderByDescending(c => c.PointsPerSecond)
            .ThenByDescending(c => c.Points)
            .ToArray();
        if (eligible.Length == 0) return new MoMPlan(Array.Empty<Guid>(), null);

        var taken = new List<MoMPlanChart>();
        var spent = TimeSpan.Zero;
        foreach (var chart in eligible)
        {
            if (spent >= window) break;

            taken.Add(chart);
            spent += chart.Duration + restPerChart;
        }

        if (taken.Count == 0) return new MoMPlan(Array.Empty<Guid>(), null);

        var held = taken.Select(c => c.ChartId).ToHashSet();
        var biggest = eligible.Where(c => !held.Contains(c.ChartId))
            .MaxBy(c => c.Points);
        if (biggest != null && biggest.Points > taken[^1].Points) taken[^1] = biggest;

        return new MoMPlan(taken.Select(c => c.ChartId).ToArray(), taken[^1].ChartId);
    }

    public static (int Points, TimeSpan SongTime, TimeSpan WallClock) Totals(
        IReadOnlyList<MoMPlanChart> set, TimeSpan restPerChart)
    {
        if (set.Count == 0) return (0, TimeSpan.Zero, TimeSpan.Zero);

        var song = TimeSpan.FromTicks(set.Sum(c => c.Duration.Ticks));
        return (set.Sum(c => c.Points), song, song + restPerChart * (set.Count - 1));
    }
}
