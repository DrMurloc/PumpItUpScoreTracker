using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class PumbilityTierNames
{
    private static readonly IReadOnlyDictionary<TierListCategory, string> Names = new Dictionary<TierListCategory, string>
    {
        [TierListCategory.Overrated] = "Staple",
        [TierListCategory.VeryEasy] = "Strong",
        [TierListCategory.Easy] = "Solid",
        [TierListCategory.Medium] = "Average",
        [TierListCategory.Hard] = "Modest",
        [TierListCategory.VeryHard] = "Slim",
        [TierListCategory.Underrated] = "Poor",
        [TierListCategory.Unrecorded] = "Not in anyone's PUMBILITY"
    };

    public static readonly IReadOnlyList<TierListCategory> Tiers = new[]
    {
        TierListCategory.Overrated, TierListCategory.VeryEasy, TierListCategory.Easy, TierListCategory.Medium,
        TierListCategory.Hard, TierListCategory.VeryHard, TierListCategory.Underrated
    };

    private static readonly IReadOnlyDictionary<TierListCategory, string> PoolNames = new Dictionary<TierListCategory, string>
    {
        [TierListCategory.Overrated] = "Highest",
        [TierListCategory.VeryEasy] = "Very High",
        [TierListCategory.Easy] = "High",
        [TierListCategory.Medium] = "Average",
        [TierListCategory.Hard] = "Low",
        [TierListCategory.VeryHard] = "Very Low",
        [TierListCategory.Underrated] = "Lowest",
        [TierListCategory.Unrecorded] = "Not Recorded"
    };

    public static string NameOf(TierListCategory category)
    {
        return Names[category];
    }

    public static string PoolNameOf(TierListCategory category)
    {
        return PoolNames[category];
    }
}
