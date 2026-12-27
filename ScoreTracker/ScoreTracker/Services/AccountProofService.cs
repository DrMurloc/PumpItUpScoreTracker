using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Web.Services;

public sealed class AccountProofService : IAccountProofReader
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    private readonly IMemoryCache _cache;

    public AccountProofService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void RecordProof(Guid proverUserId, Guid provenUserId)
    {
        _cache.Set(Key(proverUserId, provenUserId), true, Ttl);
    }

    public bool HasProof(Guid proverUserId, Guid provenUserId)
    {
        return proverUserId == provenUserId || _cache.TryGetValue(Key(proverUserId, provenUserId), out _);
    }

    private static string Key(Guid proverUserId, Guid provenUserId)
    {
        return $"{nameof(AccountProofService)}_{proverUserId}_{provenUserId}";
    }
}
