using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Domain;

internal static class ScoreRankings
{
    public static double TieInclusivePercentile(PhoenixScore[] ascendingCohort, PhoenixScore score)
    {
        if (ascendingCohort.Length == 0) return 1.0;
        var index = ascendingCohort.Select((s, i) => (s, i))
            .FirstOrDefault(k => k.s > score, (0, -1)).i;
        return index == -1 ? 1.0 : index / (double)ascendingCohort.Length;
    }
}
