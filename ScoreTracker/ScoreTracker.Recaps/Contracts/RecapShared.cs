namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapShared(int Players)
{
    public IReadOnlyDictionary<Badge2026, int> BadgeHolders { get; init; } = new Dictionary<Badge2026, int>();
}
