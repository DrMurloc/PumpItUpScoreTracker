using ScoreTracker.Domain.Records;

namespace ScoreTracker.Translations.Domain;

internal static class TranslationBudget
{
    public static int Allowance(decimal ceilingUsd, decimal rollingSpendUsd, decimal inFlightEstimateUsd,
        decimal estimatedCostPerTextUsd, int nightlyCount)
    {
        if (nightlyCount <= 0 || estimatedCostPerTextUsd <= 0) return 0;

        var headroom = ceilingUsd - rollingSpendUsd - inFlightEstimateUsd;
        if (headroom <= 0) return 0;

        return Math.Min(nightlyCount, (int)(headroom / estimatedCostPerTextUsd));
    }

    public static decimal Cost(LanguageModelUsage usage, decimal inputPerMillionUsd, decimal outputPerMillionUsd)
    {
        return (usage.InputTokens * inputPerMillionUsd
                + usage.CacheReadInputTokens * inputPerMillionUsd * 0.1m
                + usage.CacheCreationInputTokens * inputPerMillionUsd * 1.25m
                + usage.OutputTokens * outputPerMillionUsd) / 1_000_000m;
    }
}
