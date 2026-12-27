using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Domain;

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

    public Task<ILookup<DateTimeOffset, WeeklyTournamentEntry>> EntriesOf(MixEnum mix, Month month, Func<Task<ILookup<DateTimeOffset, WeeklyTournamentEntry>>> read)
    {
        return Kept(KeyOf(mix, month, "entries"), read);
    }

    public Task<MonthView> MonthOf(MixEnum mix, Month month, Func<Task<MonthView>> read)
    {
        return month.IsRunning ? read() : Kept(KeyOf(mix, month, "month"), read);
    }

    public void LetGo()
    {
        Interlocked.Exchange(ref _untilOneChanges, new CancellationTokenSource()).Cancel();
    }

    private static string KeyOf(MixEnum mix, Month month, string what)
    {
        return CacheKeys.Mix(nameof(FinishedWeeks), mix, [what, .. month.FinishedWeeks]);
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
