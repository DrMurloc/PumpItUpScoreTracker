using Microsoft.Extensions.Caching.Memory;

namespace ScoreTracker.Web.Services;

public sealed class LeftForThePlayer(IMemoryCache cache)
{
    private static readonly TimeSpan Waits = TimeSpan.FromMinutes(2);

    public void Leave<T>(Guid account, T word) where T : class
    {
        cache.Set(Key<T>(account), word, Waits);
    }

    public T? Take<T>(Guid account) where T : class
    {
        var word = cache.Get<T>(Key<T>(account));
        cache.Remove(Key<T>(account));
        return word;
    }

    private static string Key<T>(Guid account)
    {
        return $"{nameof(LeftForThePlayer)}_{typeof(T).Name}_{account}";
    }
}

public sealed record SignInMethodConnected(string LinkResult);

public sealed record SignInTriedAsProof(string ProviderName);

public sealed record AccountKeptInstead(string Name);
