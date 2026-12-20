using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Contracts;

public static class BestAttemptPolicy
{
    public static bool Beats(PhoenixScore? storedScore, PhoenixPlate? storedPlate, bool storedIsBroken,
        PhoenixScore? incomingScore, PhoenixPlate? incomingPlate, bool incomingIsBroken)
    {
        if (storedIsBroken != incomingIsBroken) return storedIsBroken;

        var stored = storedScore == null ? -1 : (int)storedScore.Value;
        var incoming = incomingScore == null ? -1 : (int)incomingScore.Value;
        if (incoming != stored) return incoming > stored;

        return incomingPlate > storedPlate;
    }

    public static bool Beats(RecordedPhoenixScore? stored, PhoenixScore? incomingScore, PhoenixPlate? incomingPlate,
        bool incomingIsBroken)
    {
        return stored == null || Beats(stored.Score, stored.Plate, stored.IsBroken, incomingScore, incomingPlate,
            incomingIsBroken);
    }

    public static PhoenixPlate? PlateFor(bool isBroken, PhoenixPlate? plate)
    {
        return isBroken ? null : plate;
    }

    public static bool CanBeRecord(bool isStageBroken)
    {
        return !isStageBroken;
    }

    public static bool IsWalkOff(bool isBroken, PhoenixScore? score, JudgementCounts? judgements)
    {
        if (!isBroken) return false;
        if (judgements != null)
            return judgements.Perfects + judgements.Greats + judgements.Goods + judgements.Bads == 0;

        return score != null && (int)score.Value == 0;
    }
}
