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
}

[ExcludeFromCodeCoverage]
public sealed record ChartSharedBadgeRecord(string Badge, double Coverage);
