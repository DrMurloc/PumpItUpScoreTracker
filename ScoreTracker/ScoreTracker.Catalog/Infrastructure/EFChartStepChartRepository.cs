using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFChartStepChartRepository : IChartStepChartRepository
{
    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartStepChartRepository(IMemoryCache cache, IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _cache = cache;
        _factory = factory;
    }

    private static string CacheKey(Guid chartId)
    {
        return $"ChartStepChart__{chartId}";
    }

    public async Task Replace(IReadOnlyDictionary<Guid, BankedStepChart> banked,
        CancellationToken cancellationToken = default)
    {
        foreach (var chunk in banked.Chunk(200))
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var chartIds = chunk.Select(kv => kv.Key).ToArray();
            var existing = await database.Set<ChartStepChartEntity>()
                .Where(e => chartIds.Contains(e.ChartId))
                .ToDictionaryAsync(e => e.ChartId, cancellationToken);
            foreach (var (chartId, row) in chunk)
                if (existing.TryGetValue(chartId, out var entity))
                {
                    entity.Vintage = row.Vintage;
                    entity.UpdatedAt = row.UpdatedAt;
                    entity.Payload = row.Payload;
                }
                else
                {
                    database.Set<ChartStepChartEntity>().Add(new ChartStepChartEntity
                    {
                        ChartId = chartId,
                        Vintage = row.Vintage,
                        UpdatedAt = row.UpdatedAt,
                        Payload = row.Payload
                    });
                }

            await database.SaveChangesAsync(cancellationToken);
            foreach (var (chartId, _) in chunk) _cache.Remove(CacheKey(chartId));
        }
    }

    public async Task<IReadOnlySet<Guid>> GetChartsWithOne(IReadOnlyCollection<Guid> among, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ChartStepChartEntity>().Where(e => among.Contains(e.ChartId)).Select(e => e.ChartId).ToHashSetAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetVintages(CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ChartStepChartEntity>().GroupBy(e => e.Vintage).OrderByDescending(vintage => vintage.Max(e => e.UpdatedAt)).Select(vintage => vintage.Key).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<(Guid ChartId, string Key)>> GetKeysOf(string vintage, string source, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var keys = await (from steps in database.Set<ChartStepChartEntity>() join alias in database.Set<ExternalChartAliasEntity>() on steps.ChartId equals alias.ChartId where steps.Vintage == vintage && alias.Source == source select new { steps.ChartId, alias.ExternalKey })
            .ToArrayAsync(cancellationToken);
        return keys.Select(each => (each.ChartId, each.ExternalKey)).ToArray();
    }

    public async Task<BankedStepChart?> Get(Guid chartId, CancellationToken cancellationToken = default)
    {
        return await _cache.GetOrCreateAsync(CacheKey(chartId), async entry =>
        {
            entry.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromDays(14);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var entity = await database.Set<ChartStepChartEntity>()
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.ChartId == chartId, cancellationToken);
            return entity == null
                ? null
                : new BankedStepChart(entity.Vintage, entity.UpdatedAt, entity.Payload);
        });
    }
}
