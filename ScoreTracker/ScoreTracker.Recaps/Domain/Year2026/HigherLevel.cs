using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record HigherLevel(ChartType Type, int From, int To)
{
    public int Levels => To - From;

    public static IEnumerable<HigherLevel> Between(IEnumerable<Chart> before, IEnumerable<Chart> now)
    {
        var (from, to) = (HardestByType(before), HardestByType(now));
        return from.Where(type => to.GetValueOrDefault(type.Key) > type.Value)
            .Select(type => new HigherLevel(type.Key, type.Value, to[type.Key]));
    }

    private static IReadOnlyDictionary<ChartType, int> HardestByType(IEnumerable<Chart> charts)
    {
        return charts.Where(chart => chart.IsASingleOrDouble()).GroupBy(chart => chart.Type)
            .ToDictionary(type => type.Key, type => type.Max(chart => (int)chart.Level));
    }
}
