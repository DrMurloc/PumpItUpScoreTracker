namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapShared(int Players)
{
    public IReadOnlyDictionary<Badge2026, int> BadgeHolders { get; init; } = new Dictionary<Badge2026, int>();

    public IReadOnlyDictionary<Achievement2026, int> AchievementHolders { get; init; } =
        new Dictionary<Achievement2026, int>();
}
