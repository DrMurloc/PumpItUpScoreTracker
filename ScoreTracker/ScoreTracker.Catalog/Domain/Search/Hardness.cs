using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Search;

internal static class Hardness
{
    private const double MiddleOfALevel = .5;
    private const double MoreThanAnyScoringLevel = 100;

    public static bool IsBeforeExceed(this PqlMixes mixes, int chart)
    {
        return mixes.AreSeveral && mixes.Charts[chart].Chart.Mix.HasTheOldScale();
    }

    public static double HardnessOf(this PqlMixes mixes, int chart)
    {
        if (mixes.IsBeforeExceed(chart)) return 0;
        int level = mixes.Charts[chart].Chart.Level;
        return level * MoreThanAnyScoringLevel + (mixes.Charts[chart].ScoringLevel ?? level + MiddleOfALevel);
    }

    public static IEnumerable<int> HardestFirst(this PqlMixes mixes, PqlChartSet found)
    {
        return Enumerable.Range(0, mixes.Charts.Count).Where(found.Holds).OrderByDescending(mixes.HardnessOf);
    }
}
