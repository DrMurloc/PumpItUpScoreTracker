using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class CoOpBoardCalculator
{
    private static readonly DifficultyLevel PlaceholderLevel = DifficultyLevel.From(2);

    public static ScoringConfiguration EstimateScoring(MixEnum mix)
    {
        return ScoringConfiguration.PumbilityScoring(mix, true);
    }

    public static PhoenixPlate InferredPlate(PhoenixScore score)
    {
        return (int)score switch
        {
            >= 1_000_000 => PhoenixPlate.PerfectGame,
            >= 995_000 => PhoenixPlate.UltimateGame,
            _ => PhoenixPlate.SuperbGame
        };
    }

    public static double Rating(ScoringConfiguration estimateScoring, PhoenixScore score)
    {
        return estimateScoring.GetScore(ChartType.CoOp, PlaceholderLevel, score, InferredPlate(score));
    }
}
