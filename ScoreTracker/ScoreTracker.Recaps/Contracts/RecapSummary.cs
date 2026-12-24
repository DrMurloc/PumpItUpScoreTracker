namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapSummary(bool IsSecondAccount)
{
    public IReadOnlyList<Badge2026> Badges { get; init; } = Array.Empty<Badge2026>();
}
