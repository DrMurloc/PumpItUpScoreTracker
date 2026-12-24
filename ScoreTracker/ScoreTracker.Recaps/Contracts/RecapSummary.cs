namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapSummary(bool IsSecondAccount)
{
    public IReadOnlyList<Badge2026> Badges { get; init; } = Array.Empty<Badge2026>();

    public IReadOnlyDictionary<Achievement2026, Achieved> Achievements { get; init; } =
        new Dictionary<Achievement2026, Achieved>();
}
