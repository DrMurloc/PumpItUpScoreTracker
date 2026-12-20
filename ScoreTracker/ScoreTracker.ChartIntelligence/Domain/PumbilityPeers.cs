using ScoreTracker.Domain.Services.Contracts;

namespace ScoreTracker.ChartIntelligence.Domain;

internal static class PumbilityPeers
{
    public const string Community = "*";

    public const int PoolSize = PeerGroup.PumbilityPoolSize;

    public static IReadOnlySet<Guid>? TopPool(IEnumerable<(Guid ChartId, double Rating)> rated)
    {
        var top = rated.Where(r => r.Rating > 0)
            .OrderByDescending(r => r.Rating)
            .Take(PoolSize)
            .Select(r => r.ChartId)
            .ToHashSet();
        return top.Count >= PoolSize ? top : null;
    }

    public static string ForDifficultyTitleLevel(int level)
    {
        return $"L{level}";
    }
}
