using System.Collections.Concurrent;

namespace ScoreTracker.Recaps.Application;

internal sealed class PurgedAccounts
{
    private readonly ConcurrentDictionary<Guid, bool> _accounts = new();

    public void Add(Guid userId)
    {
        _accounts[userId] = true;
    }

    public bool Contains(Guid userId)
    {
        return _accounts.ContainsKey(userId);
    }
}
