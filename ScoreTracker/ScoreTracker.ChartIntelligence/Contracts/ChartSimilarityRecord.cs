namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartSimilarityRecord(
    Guid ChartId,
    double Score,
    double SkillScore,
    double IntensityScore,
    IReadOnlyList<ChartSharedBadgeRecord> SharedBadges)
{
    public const double MatchFloor = 0.55;

    private const double SmallestShareToName = 0.15;

    private const int MostBadgesToName = 3;

    public IEnumerable<ChartSharedBadgeRecord> BadgesToName =>
        SharedBadges.Where(badge => badge.Coverage >= SmallestShareToName).Take(MostBadgesToName);
}

[ExcludeFromCodeCoverage]
public sealed record ChartSharedBadgeRecord(string Badge, double Coverage);
