using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.WeeklyChallenge.Contracts;

public static class WeeklyBoardOrder
{
    public static (int Group, int Rank, int TypeRank, string Name) SortKey(Chart? chart)
    {
        if (chart == null) return (2, 0, 0, string.Empty);
        var name = chart.Song.Name.ToString();
        if (chart.Type == ChartType.CoOp)
            return (1, chart.PlayerCount == 2 ? int.MaxValue : chart.PlayerCount, 0, name);
        return (0, -(int)chart.Level, chart.Type == ChartType.Single ? 0 : 1, name);
    }
}
