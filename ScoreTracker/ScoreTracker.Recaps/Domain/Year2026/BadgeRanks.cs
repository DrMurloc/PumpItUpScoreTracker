using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class BadgeRanks
{
    private readonly IReadOnlyDictionary<Badge2026, IReadOnlyList<(Guid Person, double Value)>> _measured;

    public BadgeRanks(IEnumerable<PlayersYear> people)
    {
        _measured = people.SelectMany(person => Badges.All.Keys.Select(badge => (Badge: badge, person.Person, Measured: person.Measured(badge))))
            .Where(badge => badge.Measured != null).GroupBy(badge => badge.Badge)
            .ToDictionary(badge => badge.Key, badge => (IReadOnlyList<(Guid, double)>)badge
                .Select(measured => (measured.Person, measured.Measured!.Value.Value)).ToArray());
    }

    public BadgeRank Of(PlayersYear year, Badge2026 badge)
    {
        var (own, bar) = (year.ValueOf(badge), Badges.All[badge].Bar);
        var (place, people) = (1, 1);
        foreach (var other in _measured.GetValueOrDefault(badge) ?? Array.Empty<(Guid Person, double Value)>())
        {
            if (other.Person == year.Person) continue;

            people++;
            if (bar.PutsAhead(other.Value, own)) place++;
        }

        return new BadgeRank(place, people);
    }

    public bool IsAnybodyAheadOf(PlayersYear year, Badge2026 badge, IReadOnlyCollection<Guid> among)
    {
        var (own, bar) = (year.ValueOf(badge), Badges.All[badge].Bar);
        return _measured[badge].Any(other => among.Contains(other.Person) && bar.PutsAhead(other.Value, own));
    }
}

internal readonly record struct BadgeRank(int Place, int People)
{
    public double Worth => -Math.Log10(Place / (double)People);

    public double AheadOf => 1 - Place / (double)People;
}
