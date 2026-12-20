using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class BoardRowPricing
{
    public static double Price(ScoringConfiguration scoring, ChartType type, int level, int score)
    {
        var phoenixScore = PhoenixScore.From(score);
        return scoring.GetScore(type, DifficultyLevel.From(level), phoenixScore,
            ScoringConfiguration.ExpectedPlateForScore(phoenixScore));
    }

    public static ChartType? TypeOf(string? chartType)
    {
        return Enum.TryParse<ChartType>(chartType, out var type) && Enum.IsDefined(type) ? type : null;
    }
}
