using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Application;

internal sealed class ActivityPictures(IMemoryCache cache, IServiceScopeFactory scopes)
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(10);

    private static readonly object Gate = new();

    public async Task<ActivityPicture> Get(MixEnum mix, CancellationToken cancellationToken)
    {
        var key = CacheKeys.Mix(nameof(ActivityPictures), mix);
        Task<ActivityPicture> shared;
        lock (Gate)
        {
            shared = cache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = KeptFor;
                return Task.Run(() => Draw(key, mix));
            })!;
        }

        return await shared.WaitAsync(cancellationToken);
    }

    private async Task<ActivityPicture> Draw(string key, MixEnum mix)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var now = services.GetRequiredService<IDateTimeOffsetAccessor>().Now;
            var since = ActivityCounter.ReadsSince(now);
            var sessions = services.GetRequiredService<IPlayedSessionReader>()
                .GetSessionsSince(mix, since, CancellationToken.None);
            var gains = services.GetRequiredService<IMediator>()
                .Send(new GetSessionGainsQuery(mix, since), CancellationToken.None);
            var communities = services.GetRequiredService<ICommunityRepository>()
                .GetEverybody(CancellationToken.None);
            await Task.WhenAll(sessions, gains, communities);
            return ActivityCounter.Draw(now, await sessions, await gains, await communities);
        }
        catch
        {
            lock (Gate) cache.Remove(key);
            throw;
        }
    }
}
