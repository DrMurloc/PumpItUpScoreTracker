using Microsoft.Extensions.Caching.Memory;

namespace ScoreTracker.Data.Persistence;

public static class KeptAnswers
{
    public static Task<T> Keep<T>(this IMemoryCache cache, string key, TimeSpan howLong, Func<Task<T>> ask,
        CancellationToken cancellationToken = default)
    {
        return cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = howLong;
            return new Lazy<Task<T>>(() => Task.Run(AskOrForget));
        })!.Value.WaitAsync(cancellationToken);

        async Task<T> AskOrForget()
        {
            try
            {
                return await ask();
            }
            catch
            {
                cache.Remove(key);
                throw;
            }
        }
    }
}
