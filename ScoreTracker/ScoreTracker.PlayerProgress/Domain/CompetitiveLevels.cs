using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal static class CompetitiveLevels
{
    public static int Floor(MixEnum mix, ChartType type, PlayerStatsRecord stats) =>
        (int)Math.Floor(type == ChartTypeCategory.Single.TypeOn(mix) ? stats.SinglesCompetitiveLevel
            : type == ChartTypeCategory.Double.TypeOn(mix) ? stats.DoublesCompetitiveLevel
            : stats.CompetitiveLevel);
}
