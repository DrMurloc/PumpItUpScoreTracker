namespace ScoreTracker.ChartIntelligence.Domain;

[ExcludeFromCodeCoverage]
internal sealed record ChartSimilarityEdge(
    Guid SimilarChartId,
    double Score,
    double SkillScore,
    double IntensityScore,
    IReadOnlyList<SharedBadgeCoverage> SharedBadges);

[ExcludeFromCodeCoverage]
internal sealed record SharedBadgeCoverage(string Badge, double Coverage);
