using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace ScoreTracker.Tests.E2E.Support;

internal sealed class SeedGuardedCache() : MemoryCache(new MemoryCacheOptions()), IMemoryCache
{
    private CancellationTokenSource _untilTheNextSeed = new();

    ICacheEntry IMemoryCache.CreateEntry(object key)
    {
        var entry = CreateEntry(key);
        entry.AddExpirationToken(new CancellationChangeToken(_untilTheNextSeed.Token));
        return entry;
    }

    public void Forget()
    {
        Interlocked.Exchange(ref _untilTheNextSeed, new CancellationTokenSource()).Cancel();
        Clear();
    }
}
