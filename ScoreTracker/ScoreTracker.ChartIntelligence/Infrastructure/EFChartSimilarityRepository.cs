using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.ChartIntelligence.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Infrastructure;

internal sealed class EFChartSimilarityRepository : IChartSimilarityRepository
{
    private const int ChartsAtOnce = 200;

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartSimilarityRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task ReplaceEdges(MixEnum mix,
        IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> edgesByChart, DateTimeOffset computedAt,
        CancellationToken cancellationToken)
    {
        foreach (var some in edgesByChart.Chunk(ChartsAtOnce))
            await WriteWhatChanged(MixIds.For(mix), some, computedAt, cancellationToken);
    }

    private async Task WriteWhatChanged(Guid mixId,
        KeyValuePair<Guid, IReadOnlyList<ChartSimilarityEdge>>[] edgesByChart, DateTimeOffset computedAt,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chartIds = edgesByChart.Select(kv => kv.Key).ToArray();
        var stored = await database.Set<ChartSimilarityEntity>()
            .Where(e => e.MixId == mixId && chartIds.Contains(e.ChartId))
            .ToDictionaryAsync(e => (e.ChartId, e.SimilarChartId), cancellationToken);

        foreach (var (chartId, edges) in edgesByChart)
        foreach (var edge in edges)
        {
            var signals = JsonSerializer.Serialize(new SignalsDto(edge.SkillScore, edge.IntensityScore,
                edge.SharedBadges.Select(b => new SharedBadgeDto(b.Badge, b.Coverage)).ToArray()));
            if (!stored.Remove((chartId, edge.SimilarChartId), out var row))
                database.Add(row = new ChartSimilarityEntity
                    { MixId = mixId, ChartId = chartId, SimilarChartId = edge.SimilarChartId });
            else if (row.Score == edge.Score && row.SignalsJson == signals)
                continue;

            row.Score = edge.Score;
            row.SignalsJson = signals;
            row.ComputedAt = computedAt;
        }

        database.RemoveRange(stored.Values);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChartSimilarityEdge>> GetEdges(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var entities = await database.Set<ChartSimilarityEntity>()
            .Where(e => e.MixId == mixId && e.ChartId == chartId)
            .ToArrayAsync(cancellationToken);
        return entities
            .OrderByDescending(e => e.Score)
            .Select(e =>
            {
                var signals = JsonSerializer.Deserialize<SignalsDto>(e.SignalsJson);
                return new ChartSimilarityEdge(e.SimilarChartId, e.Score, signals?.Skill ?? 0,
                    signals?.Intensity ?? 0,
                    signals?.SharedBadges?.Select(b => new SharedBadgeCoverage(b.Badge, b.Coverage)).ToArray()
                    ?? Array.Empty<SharedBadgeCoverage>());
            })
            .ToArray();
    }

    private sealed record SignalsDto(double? Skill, double? Intensity, SharedBadgeDto[]? SharedBadges);

    private sealed record SharedBadgeDto(string Badge, double Coverage);
}
