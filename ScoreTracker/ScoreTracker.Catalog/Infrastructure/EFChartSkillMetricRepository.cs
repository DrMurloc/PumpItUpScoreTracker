using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFChartSkillMetricRepository : IChartSkillMetricRepository, IChartSkillReader
{
    private const string BracketShare = PiuCenterMetrics.BadgeFractionPrefix + "bracket";
    private const decimal FirstReleaseTooLongForTheColumn = 100_000;
    private const decimal TimesShorter = 1_000;
    private static readonly TimeSpan MetricsKept = TimeSpan.FromDays(14);

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartSkillMetricRepository(IMemoryCache cache, IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _cache = cache;
        _factory = factory;
    }

    private static string CacheKey(string source)
    {
        return $"ChartSkillMetrics__{source}";
    }

    public async Task ReplaceChartMetrics(Guid chartId, string source, IEnumerable<ChartSkillMetric> metrics,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var existing = await database.Set<ChartSkillMetricEntity>()
            .Where(e => e.ChartId == chartId && e.Source == source)
            .ToArrayAsync(cancellationToken);
        database.Set<ChartSkillMetricEntity>().RemoveRange(existing);
        await database.Set<ChartSkillMetricEntity>().AddRangeAsync(metrics.Select(m => new ChartSkillMetricEntity
        {
            ChartId = chartId,
            Source = source,
            MetricName = m.MetricName,
            Value = AsItFits(m),
            Grade = m.Grade
        }), cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        _cache.Remove(CacheKey(source));
    }

    public async Task ReplaceChartMetrics(string source,
        IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>> metricsByChart,
        CancellationToken cancellationToken = default)
    {
        foreach (var chunk in metricsByChart.Chunk(500))
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var chartIds = chunk.Select(kv => kv.Key).ToArray();
            var existing = await database.Set<ChartSkillMetricEntity>()
                .Where(e => e.Source == source && chartIds.Contains(e.ChartId))
                .ToArrayAsync(cancellationToken);
            database.Set<ChartSkillMetricEntity>().RemoveRange(existing);
            await database.Set<ChartSkillMetricEntity>().AddRangeAsync(chunk
                .SelectMany(kv => kv.Value.Select(m => new ChartSkillMetricEntity
                {
                    ChartId = kv.Key,
                    Source = source,
                    MetricName = m.MetricName,
                    Value = AsItFits(m),
                    Grade = m.Grade
                })), cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
        }

        if (metricsByChart.Count > 0) _cache.Remove(CacheKey(source));
    }

    public async Task<IReadOnlyList<ChartSkillMetric>> GetMetrics(IEnumerable<Guid> chartIds, string source,
        CancellationToken cancellationToken = default)
    {
        var bySource = await GetAllMetrics(source, cancellationToken);
        return chartIds.Distinct()
            .SelectMany(id => bySource.TryGetValue(id, out var metrics)
                ? metrics
                : Array.Empty<ChartSkillMetric>())
            .ToArray();
    }

    public async Task<IReadOnlySet<Guid>> GetChartIdsWithMetrics(string source,
        CancellationToken cancellationToken = default)
    {
        return (await GetAllMetrics(source, cancellationToken)).Keys.ToHashSet();
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>> GetMetricsByChart(string source,
        CancellationToken cancellationToken = default)
    {
        return await GetAllMetrics(source, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetBracketShares(CancellationToken cancellationToken = default)
    {
        return (await GetAllMetrics(PiuCenterMetrics.Source, cancellationToken)).Values
            .SelectMany(metrics => metrics.Where(m => m.MetricName == BracketShare))
            .ToDictionary(m => m.ChartId, m => m.Value);
    }

    private static decimal AsItFits(ChartSkillMetric metric) => metric is { MetricName: PiuCenterMetrics.DataVersion, Value: >= FirstReleaseTooLongForTheColumn } ? -metric.Value / TimesShorter : metric.Value;

    private static decimal Whole(ChartSkillMetricEntity row) => row is { MetricName: PiuCenterMetrics.DataVersion, Value: < 0 } ? -row.Value * TimesShorter : row.Value;

    private Task<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>> GetAllMetrics(string source,
        CancellationToken cancellationToken)
    {
        return _cache.Keep(CacheKey(source), MetricsKept, () => ReadAllMetrics(source), cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>> ReadAllMetrics(string source)
    {
        await using var database = await _factory.CreateDbContextAsync();
        return (await database.Set<ChartSkillMetricEntity>()
                .AsNoTracking()
                .Where(e => e.Source == source)
                .ToArrayAsync())
            .GroupBy(e => e.ChartId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ChartSkillMetric>)g
                .Select(e => new ChartSkillMetric(e.ChartId, e.MetricName, Whole(e), e.Grade))
                .ToArray());
    }
}
