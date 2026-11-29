using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed record CohortReading(CohortLevelSpread Spread, CohortArchetypeSpread Archetypes,
        PoolTypeSplit? Split, DateTimeOffset? BoardAsOf);

    internal sealed class PumbilityCohortCache : IDisposable
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

        private const int MaxEntries = 500;

        private readonly MemoryCache _cache;

        private readonly object _gate = new();

        public PumbilityCohortCache()
        {
            _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = MaxEntries });
        }

        public void Dispose()
        {
            _cache.Dispose();
        }

        public Task<CohortReading> GetOrAdd(MixEnum mix, PumbilityPool pool, Name band,
            Func<Task<CohortReading>> compute)
        {
            var key = CacheKeys.Mix(nameof(PumbilityCohortCache), mix, pool, band);
            if (_cache.TryGetValue(key, out Task<CohortReading>? running) && running != null) return running;

            lock (_gate)
            {
                if (_cache.TryGetValue(key, out running) && running != null) return running;

                var started = Run(key, compute);
                if (started.IsFaulted) return started;

                _cache.Set(key, started, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = Lifetime,
                    Size = 1
                });
                return started;
            }
        }

        private async Task<CohortReading> Run(string key, Func<Task<CohortReading>> compute)
        {
            try
            {
                return await compute();
            }
            catch
            {
                _cache.Remove(key);
                throw;
            }
        }
    }
}
