namespace ScoreTracker.SharedKernel.Models;

public static class BreakPositionSolver
{
    public static decimal? Place(int judged, IReadOnlyList<decimal> eventTimes, int noteCount)
    {
        if (judged <= 0 || noteCount <= 0 || eventTimes.Count == 0) return null;

        var rescaled = (int)Math.Round(judged * (decimal)eventTimes.Count / noteCount,
            MidpointRounding.AwayFromZero);
        var index = Math.Clamp(rescaled, 1, eventTimes.Count);
        return eventTimes[index - 1];
    }

    public static IReadOnlyList<BreakPinCluster> Cluster(IEnumerable<decimal> times)
    {
        return times.GroupBy(t => t)
            .OrderBy(g => g.Key)
            .Select(g => new BreakPinCluster(g.Key, g.Count(), g.Key, g.Key))
            .ToArray();
    }
}

[ExcludeFromCodeCoverage]
public readonly record struct BreakPinCluster(decimal Time, int Count, decimal From, decimal To);
