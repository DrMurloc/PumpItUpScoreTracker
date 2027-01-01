using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class PqlFactKeeper(Func<ChartCatalog, Task<PqlSheet>> layOut, IMemoryCache cache,
    IDateTimeOffsetAccessor clock, ILogger<PqlFactKeeper> logger)
{
    private const string CacheKey = "Pql__EveryMix__Facts";

    private readonly Lock _gate = new();
    private LayingOut? _layingOut;

    public async Task<PqlMixes> Get(ChartCatalog catalog, IReadOnlyCollection<MixEnum> mixes,
        CancellationToken cancellationToken)
    {
        var facts = WithWhatWasLearned(catalog, await GetKept(catalog).WaitAsync(cancellationToken)).EveryMix;
        return mixes.Distinct().Count() == facts.Each.Count ? facts : facts.LookingAt(mixes);
    }

    private Task<Kept> GetKept(ChartCatalog catalog)
    {
        lock (_gate)
        {
            if (Find(catalog) is { } kept) return Task.FromResult(kept);
            return _layingOut is { } now && catalog.IsFromTheSameReadingAs(now.From) ? now.Facts : Start(catalog);
        }
    }

    private Kept? Find(ChartCatalog catalog)
    {
        return cache.TryGetValue(CacheKey, out Kept? kept) && catalog.IsFromTheSameReadingAs(kept!.From) ? kept : null;
    }

    private Task<Kept> Start(ChartCatalog catalog)
    {
        var now = _layingOut = new LayingOut(catalog);
        return now.Facts = LayOut(now);
    }

    private async Task<Kept> LayOut(LayingOut now)
    {
        try
        {
            var until = clock.Now + ChartFactReader.UntilNextRecount(clock.Now);
            var kept = new Kept(now.From, new PqlMixes(await layOut(now.From).ConfigureAwait(false),
                Enum.GetValues<MixEnum>()), until);
            lock (_gate)
            {
                if (_layingOut == now) Keep(kept);
            }

            return kept;
        }
        catch (Exception e)
        {
            logger.LogError(e, "What filters ask about the charts of every mix could not be laid out");
            throw;
        }
        finally
        {
            lock (_gate)
            {
                if (_layingOut == now) _layingOut = null;
            }
        }
    }

    private Kept WithWhatWasLearned(ChartCatalog catalog, Kept kept)
    {
        if (kept.From == catalog) return kept;
        lock (_gate)
        {
            if (Find(catalog) is { } now) kept = now;
            if (kept.From == catalog) return kept;
            kept = kept with { From = catalog, EveryMix = kept.EveryMix.WithTheNoteCountsOf(catalog) };
            Keep(kept);
            return kept;
        }
    }

    private void Keep(Kept kept)
    {
        if (kept.Until - clock.Now is var left && left > TimeSpan.Zero) cache.Set(CacheKey, kept, left);
    }

    private sealed class LayingOut(ChartCatalog from)
    {
        public ChartCatalog From { get; } = from;

        public Task<Kept> Facts { get; set; } = null!;
    }

    private sealed record Kept(ChartCatalog From, PqlMixes EveryMix, DateTimeOffset Until);
}
