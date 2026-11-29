namespace ScoreTracker.Catalog.Domain;

internal interface IChartSkillMetricRepository
{
    Task ReplaceChartMetrics(Guid chartId, string source, IEnumerable<ChartSkillMetric> metrics,
        CancellationToken cancellationToken = default);

    Task ReplaceChartMetrics(string source,
        IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>> metricsByChart,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartSkillMetric>> GetMetrics(IEnumerable<Guid> chartIds, string source,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>> GetMetricsByChart(string source,
        CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetChartIdsWithMetrics(string source, CancellationToken cancellationToken = default);
}
