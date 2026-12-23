using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public sealed class ChallengeEntryPricing(MixEnum mix)
{
    private readonly ScoringConfiguration _scoring = ScoringConfiguration.PumbilityScoring(mix, false);

    public double ValueOf(Chart chart, PhoenixScore score, PhoenixPlate? plate, bool isBroken)
    {
        return _scoring.GetScore(chart.Type, chart.Level, score, plate ?? PhoenixPlate.RoughGame, isBroken);
    }
}
