using ScoreTracker.ChartIntelligence.Contracts;

namespace ScoreTracker.Web.Services;

public static class PumbilityEarlyDays
{
    public static bool Applies(bool personalized, string lens, int pools)
    {
        return !personalized && lens == "PUMBILITY" && pools > 0 &&
               pools < PumbilityPoolCompositionRecord.EarlyDaysPools;
    }
}
