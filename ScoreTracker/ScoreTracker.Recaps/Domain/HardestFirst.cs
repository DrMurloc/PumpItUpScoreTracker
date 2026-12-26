using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal static class HardestFirst
{
    public static IReadOnlyList<PassedChart> Of(PlayerOnMix player)
    {
        return player.PassedCharts.Values.Where(passed => passed.Chart.Type != ChartType.CoOp && passed.BestScore != null)
            .OrderByDescending(passed => (int)passed.Chart.Level).ThenByDescending(passed => passed.BestScore)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal).ToArray();
    }
}
