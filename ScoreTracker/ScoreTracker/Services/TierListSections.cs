using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class TierListSections
{
    private static readonly IReadOnlyDictionary<TierListCategory, string> Names = new Dictionary<TierListCategory, string>
    {
        [TierListCategory.Overrated] = "1+ Level Easier",
        [TierListCategory.VeryEasy] = "Very Easy",
        [TierListCategory.Easy] = "Easy",
        [TierListCategory.Medium] = "Medium",
        [TierListCategory.Hard] = "Hard",
        [TierListCategory.VeryHard] = "Very Hard",
        [TierListCategory.Underrated] = "1+ Level Harder",
        [TierListCategory.Unrecorded] = "Not Rated"
    };

    public static string NameOf(TierListCategory tier)
    {
        return Names[tier];
    }

    public static IEnumerable<SongTierListEntry> InOrder(IEnumerable<SongTierListEntry> entries,
        IDictionary<Guid, double> scoringLevels)
    {
        return entries
            .OrderBy(e => EasiestFirst(e.Category))
            .ThenBy(e => scoringLevels.TryGetValue(e.ChartId, out var level) ? level : 0)
            .ThenBy(e => e.Order);
    }

    public static IEnumerable<IGrouping<TierListCategory, SongTierListEntry>> ByTier(
        IEnumerable<SongTierListEntry> entries, IDictionary<Guid, double> scoringLevels)
    {
        return InOrder(entries, scoringLevels)
            .GroupBy(e => e.Category)
            .OrderBy(g => EasiestFirst(g.Key));
    }

    private static int EasiestFirst(TierListCategory tier)
    {
        return tier == TierListCategory.Unrecorded ? int.MaxValue : (int)tier;
    }
}
