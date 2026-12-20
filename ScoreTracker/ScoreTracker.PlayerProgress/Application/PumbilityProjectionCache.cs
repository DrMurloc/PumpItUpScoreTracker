using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed record ProjectionSweep(
        IReadOnlyDictionary<Guid, PeerLadder> Ladders,
        IReadOnlyDictionary<ChartType, PeerGroup> Peers,
        IReadOnlyDictionary<ChartType, PeerPoolSummary> PeerPools);

    internal sealed class PumbilityProjectionCache : IDisposable
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

        private const int MaxEntries = 5000;

        private readonly MemoryCache _cache;

        private readonly object _gate = new();

        public PumbilityProjectionCache()
        {
            _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = MaxEntries });
        }

        public void Dispose()
        {
            _cache.Dispose();
        }

        public Task<ProjectionSweep> GetOrAdd(Guid userId, MixEnum mix,
            Func<Task<ProjectionSweep>> compute)
        {
            var key = Key(userId, mix);
            if (_cache.TryGetValue(key, out Task<ProjectionSweep>? running) &&
                running != null)
                return running;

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

        public void Evict(Guid userId, MixEnum? mix)
        {
            var mixes = mix is { } one ? new[] { one } : Enum.GetValues<MixEnum>();
            foreach (var m in mixes)
            {
                _cache.Remove(Key(userId, m));
            }
        }

        private async Task<ProjectionSweep> Run(string key, Func<Task<ProjectionSweep>> compute)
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

        private static string Key(Guid userId, MixEnum mix)
        {
            return CacheKeys.Viewer(nameof(PumbilityProjectionCache), mix, SeasonId.AllTime, userId);
        }
    }
}
