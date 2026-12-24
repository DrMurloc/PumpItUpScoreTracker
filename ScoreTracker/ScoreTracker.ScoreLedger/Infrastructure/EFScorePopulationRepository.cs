using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFScorePopulationRepository(IMemoryCache cache,
    IDbContextFactory<ChartAttemptDbContext> factory) : IScorePopulationRepository
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(6);

    public async Task<CalculatorScores?> GetLastMeasured(MixEnum mix, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey(mix), out CalculatorScores? held)) return held;

        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var last = await database.Set<CalculatorScoresEntity>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.MixId == mixId, cancellationToken);
        return last == null
            ? null
            : cache.Set(CacheKey(mix), new CalculatorScores(
                JsonSerializer.Deserialize<LevelScorePopulation[]>(last.Population)!,
                JsonSerializer.Deserialize<GradeJudgementSpread[]>(last.Spreads)!), CacheFor);
    }

    public async Task<MixBests> ReadBests(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var byLevel = new List<LevelScorePopulation>();
        var judged = new List<JudgedBest>();
        for (var slice = 0; slice < IdSlices.Count; slice++)
        {
            var part = slice;
            byLevel.AddRange(await SmallPieces.ThenRest(() => CountByLevel(mixId, part, cancellationToken),
                cancellationToken));
            judged.AddRange(await SmallPieces.ThenRest(() => ReadJudged(mixId, part, cancellationToken),
                cancellationToken));
        }

        return new MixBests(byLevel
            .GroupBy(l => l.Level)
            .OrderBy(l => l.Key)
            .Select(l => new LevelScorePopulation(l.Key, l.Sum(p => p.Total), l.Sum(p => p.Below900k),
                l.Sum(p => p.From900k), l.Sum(p => p.From950k), l.Sum(p => p.From970k), l.Sum(p => p.From980k),
                l.Sum(p => p.From990k), l.Sum(p => p.From995k)))
            .ToArray(), judged);
    }

    public async Task Keep(MixEnum mix, CalculatorScores scores, DateTimeOffset measuredAt,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await database.Set<CalculatorScoresEntity>()
            .SingleOrDefaultAsync(s => s.MixId == mixId, cancellationToken);
        if (kept == null) database.Add(kept = new CalculatorScoresEntity { MixId = mixId });

        kept.Population = JsonSerializer.Serialize(scores.Population);
        kept.Spreads = JsonSerializer.Serialize(scores.Spreads);
        kept.MeasuredAt = measuredAt;
        await database.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey(mix));
    }

    private static string CacheKey(MixEnum mix) => CacheKeys.Mix(nameof(EFScorePopulationRepository), mix);

    private async Task<LevelScorePopulation[]> CountByLevel(Guid mixId, int slice,
        CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var rows = await (
                from record in database.Set<PhoenixRecordEntity>().Slice(r => r.ChartId, slice)
                join chartMix in database.ChartMix
                    on new { record.ChartId, record.MixId } equals new { chartMix.ChartId, chartMix.MixId }
                join chart in database.Chart on record.ChartId equals chart.Id
                where record.MixId == mixId && !record.IsBroken && record.Score != null && !chartMix.IsGhost
                      && (chart.Type == nameof(ChartType.Single) || chart.Type == nameof(ChartType.Double))
                group record by chartMix.Level
                into byLevel
                select new
                {
                    Level = byLevel.Key,
                    Total = byLevel.Count(),
                    Below900k = byLevel.Sum(r => r.Score < 900_000 ? 1 : 0),
                    From900k = byLevel.Sum(r => r.Score >= 900_000 && r.Score < 950_000 ? 1 : 0),
                    From950k = byLevel.Sum(r => r.Score >= 950_000 && r.Score < 970_000 ? 1 : 0),
                    From970k = byLevel.Sum(r => r.Score >= 970_000 && r.Score < 980_000 ? 1 : 0),
                    From980k = byLevel.Sum(r => r.Score >= 980_000 && r.Score < 990_000 ? 1 : 0),
                    From990k = byLevel.Sum(r => r.Score >= 990_000 && r.Score < 995_000 ? 1 : 0),
                    From995k = byLevel.Sum(r => r.Score >= 995_000 ? 1 : 0)
                })
            .ToArrayAsync(cancellationToken);
        return rows
            .Select(r => new LevelScorePopulation(r.Level, r.Total, r.Below900k, r.From900k, r.From950k,
                r.From970k, r.From980k, r.From990k, r.From995k))
            .ToArray();
    }

    private async Task<JudgedBest[]> ReadJudged(Guid mixId, int slice, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<PhoenixRecordEntity>().Slice(r => r.ChartId, slice)
            .Where(r => r.MixId == mixId && !r.IsBroken && r.Score != null && r.Perfects != null)
            .Select(r => new JudgedBest(r.Score!.Value, r.Perfects!.Value, r.Greats!.Value, r.Goods!.Value,
                r.Bads!.Value, r.Misses!.Value, r.MaxCombo))
            .ToArrayAsync(cancellationToken);
    }
}
