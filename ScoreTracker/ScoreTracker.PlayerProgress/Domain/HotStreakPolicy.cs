namespace ScoreTracker.PlayerProgress.Domain;

internal static class HotStreakPolicy
{
    public const int MaxSeeds = 6;

    public const int TargetsPerSeed = 4;

    public const int SeedScanCap = 200;

    private const double FloorPercentile = 0.25;

    public static int PushFloor(IReadOnlyCollection<int> poolLevels)
    {
        if (poolLevels.Count == 0) return 1;
        var sorted = poolLevels.OrderBy(l => l).ToArray();
        var rank = Math.Max(1, (int)Math.Ceiling(sorted.Length * FloorPercentile));
        return sorted[rank - 1];
    }
}
