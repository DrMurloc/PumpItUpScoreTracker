using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Application;

internal sealed class FinishedWeeks(IMemoryCache cache)
{
    private static readonly TimeSpan AnHour = TimeSpan.FromHours(1);

    private CancellationTokenSource _untilOneChanges = new();

    public Task<IReadOnlyList<DateTimeOffset>> DatesOn(MixEnum mix, Func<Task<IReadOnlyList<DateTimeOffset>>> read)
    {
        return Kept(CacheKeys.Mix(nameof(FinishedWeeks), mix, "dates"), read);
    }

    public Task<IReadOnlyList<WeekBoard>> BoardsOf(MixEnum mix, DateTimeOffset date, Func<Task<IReadOnlyList<WeekBoard>>> read)
    {
        return Kept(CacheKeys.Mix(nameof(FinishedWeeks), mix, date), read);
    }

    public void LetGo()
    {
        Interlocked.Exchange(ref _untilOneChanges, new CancellationTokenSource()).Cancel();
    }

    private async Task<T> Kept<T>(string key, Func<Task<T>> read)
    {
        return (await cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = AnHour;
            entry.AddExpirationToken(new CancellationChangeToken(_untilOneChanges.Token));
            return read();
        }))!;
    }
}
