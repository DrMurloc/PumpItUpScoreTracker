using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Domain;

internal sealed class KnownPlayers(Dictionary<Guid, KnownPlayer> players, Dictionary<Guid, DateTimeOffset?> lastSaves)
{
    private const int OneInHowManyMayBeMissing = 50;

    private readonly HashSet<Guid> _setAside = new();

    public IReadOnlyDictionary<Guid, KnownPlayer> All => players;

    public bool AreNearlyAll(Func<Guid, bool> there)
    {
        return lastSaves.Keys.Count(player => !there(player)) * OneInHowManyMayBeMissing <= lastSaves.Count;
    }

    public bool HasAPartOfThisMaking(Guid player)
    {
        return players.GetValueOrDefault(player) is { Part: not null, MadeBy: RulesOf2026.MadeBy };
    }

    public IReadOnlyList<Guid> WhoIsBehind()
    {
        return WithWhoIsNotCompared(lastSaves
            .Where(player => players.GetValueOrDefault(player.Key)?.WorkedOutAt < player.Value).Select(player => player.Key)
            .Concat(players.Keys.Where(player => !lastSaves.ContainsKey(player)))
            .Concat(lastSaves.Keys.Where(player => players.GetValueOrDefault(player)?.MadeBy != RulesOf2026.MadeBy)));
    }

    public IReadOnlyList<Guid> WhoIsBehindAtTheEnd(DateTimeOffset finalFrom)
    {
        return WithWhoIsNotCompared(players.Where(player => player.Value.MadeBy != null && player.Value.WorkedOutAt < finalFrom)
            .Select(player => player.Key));
    }

    public void Put(WorkedOut player, DateTimeOffset workedOutAt)
    {
        var summary = player.Part is { Year: null } ? null : player.Recap?.Summary ?? players.GetValueOrDefault(player.UserId)?.Summary;
        players[player.UserId] = new KnownPlayer(player.Part, summary, workedOutAt, RulesOf2026.MadeBy, player.IsCompared);
        lastSaves[player.UserId] = null;
        _setAside.Remove(player.UserId);
    }

    public void LeaveOutUntilTheNextStart(IEnumerable<Guid> some)
    {
        foreach (var player in some) players[player] = players[player] with { Part = null };
    }

    public void SetAside(Guid player)
    {
        _setAside.Add(player);
    }

    public void Remove(Guid player)
    {
        players.Remove(player);
        lastSaves.Remove(player);
    }

    private IReadOnlyList<Guid> WithWhoIsNotCompared(IEnumerable<Guid> behind)
    {
        var notCompared = players.Where(player => player.Value is { MadeBy: RulesOf2026.MadeBy, IsCompared: false })
            .Select(player => player.Key);
        return (AreNearlyAll(HasAPartOfThisMaking) ? behind.Concat(notCompared) : behind)
            .Distinct().Where(player => !_setAside.Contains(player)).ToArray();
    }
}
