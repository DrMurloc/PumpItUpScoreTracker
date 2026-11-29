using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Infrastructure;

internal sealed class HardmodeChartReader : IHardmodeChartReader
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(6);

    private readonly IMemoryCache _cache;
    private readonly IHardmodeChartRepository _repository;

    public HardmodeChartReader(IHardmodeChartRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    internal static string CacheKey(MixEnum mix) => CacheKeys.Mix(nameof(HardmodeChartReader), mix);

    internal static string MostHeldCacheKey(MixEnum mix) =>
        CacheKeys.Mix(nameof(HardmodeChartReader), mix, "MostHeld");

    public async Task<IReadOnlyList<HardmodeChartEntry>> GetQualifyingCharts(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKey(mix), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheFor;
            var charts = await _repository.Get(mix, cancellationToken);
            return (IReadOnlyList<HardmodeChartEntry>)charts
                .Select(c => new HardmodeChartEntry(c.ChartId, c.ChartType, c.Level, c.Points, c.Holders,
                    c.FolderSize, c.FolderCut)).ToArray();
        }))!;
    }

    public async Task<IReadOnlyList<HardmodeChartEntry>> GetMostHeldCharts(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(MostHeldCacheKey(mix), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheFor;
            var charts = await _repository.GetMostHeld(mix, cancellationToken);
            return (IReadOnlyList<HardmodeChartEntry>)charts
                .Select(c => new HardmodeChartEntry(c.ChartId, c.ChartType, c.Level, c.Points, c.Holders,
                    c.FolderSize, c.FolderCut)).ToArray();
        }))!;
    }
}
