using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class CatalogMemory(ChartFactReader facts, IMemoryCache cache)
{
    public async Task<T> Get<T>(ChartCatalog catalog, string key, Func<Task<T>> make)
    {
        if (cache.TryGetValue(key, out (ChartCatalog From, T Made) kept) && catalog.IsFromTheSameReadingAs(kept.From))
            return kept.Made;

        var made = await make();
        cache.Set(key, (catalog, made), facts.UntilNextRecount());
        return made;
    }
}
