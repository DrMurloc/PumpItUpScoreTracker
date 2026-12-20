namespace ScoreTracker.Catalog.Domain;

[ExcludeFromCodeCoverage]
internal sealed record ChartSkillMetric(
    Guid ChartId,
    string MetricName,
    decimal Value,
    string? Grade);
