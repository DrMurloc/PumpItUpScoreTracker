using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public static class CrowdedRanking
{
    public const int Places = 300;

    public static int Bar(ChartType type, DifficultyLevel level)
    {
        var paired = type == ChartType.Single ? (int)level + 1 : (int)level;
        return paired <= 21 ? 975_000 : paired <= 23 ? 970_000 : 960_000;
    }

    public static bool HidesHolders(Chart chart, OfficialChartRanking ranking)
    {
        return ranking.Places >= Places && ranking.LowestScore >= Bar(chart.Type, chart.Level);
    }
}
