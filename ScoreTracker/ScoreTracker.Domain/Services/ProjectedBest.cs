using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public static class ProjectedBest
{
    public static (PhoenixScore Score, PhoenixPlate Plate) After(RecordedPhoenixScore? held, PhoenixScore score,
        PhoenixPlate plate)
    {
        if (held is not { Score: { } heldScore, IsBroken: false }) return (score, plate);

        var heldPlate = held.Plate ?? PhoenixPlate.RoughGame;
        return (heldScore > score ? heldScore : score, heldPlate > plate ? heldPlate : plate);
    }

    public static double Value(ScoringConfiguration scoring, Chart chart, PhoenixScore score, PhoenixPlate plate,
        RecordedPhoenixScore? held)
    {
        var (bestScore, bestPlate) = After(held, score, plate);
        return scoring.GetScore(chart, bestScore, bestPlate, false);
    }

    public static PhoenixPlate PeerPlate(PhoenixScore projected, RecordedPhoenixScore? held)
    {
        return RaisesScore(projected, held)
            ? ScoringConfiguration.ExpectedPlateForScore(projected)
            : PhoenixPlate.RoughGame;
    }

    public static bool RaisesScore(PhoenixScore projected, RecordedPhoenixScore? held)
    {
        return held is not { Score: { } heldScore, IsBroken: false } || projected > heldScore;
    }
}
