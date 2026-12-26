using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Domain;

internal sealed record Arrivals(IReadOnlyDictionary<Guid, DateTimeOffset> FirstSeen, ILookup<Guid, DateTimeOffset> Imports)
{
    public bool IsNew(Guid player)
    {
        return TheStart.IsNew(FirstSeenOf(player), Imports[player]);
    }

    public DateTimeOffset? FirstSeenOf(Guid player)
    {
        return FirstSeen.TryGetValue(player, out var seen) ? seen : null;
    }

    public int SeenBefore(Guid player)
    {
        return IsNew(player) ? FirstSeen.Values.Count(seen => seen < FirstSeen[player]) : 0;
    }
}
