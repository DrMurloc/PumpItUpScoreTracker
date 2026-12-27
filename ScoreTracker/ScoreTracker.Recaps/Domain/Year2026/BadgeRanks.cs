using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class BadgeRanks(Func<Badge2026, IEnumerable<(Guid Person, MeasuredBadge Measured)>> measuredFor)
{
    private readonly Dictionary<Badge2026, IReadOnlyList<(Guid Person, MeasuredBadge Measured)>> _measured = new();

    public BadgeRank Of(PlayersYear year, Badge2026 badge)
    {
        var (own, bar) = (year.ValueOf(badge), Badges.All[badge].Bar);
        var (place, people) = (1, 1);
        foreach (var other in MeasuredFor(badge))
        {
            if (other.Person == year.Person) continue;

            people++;
            if (bar.PutsAhead(other.Measured.Value, own)) place++;
        }

        return new BadgeRank(place, people);
    }

    public bool IsAnybodyAheadOf(PlayersYear year, Badge2026 badge, IReadOnlyCollection<Guid> among)
    {
        var (own, bar) = (year.ValueOf(badge), Badges.All[badge].Bar);
        return MeasuredFor(badge).Any(other => among.Contains(other.Person) && bar.PutsAhead(other.Measured.Value, own));
    }

    public bool IsAnybodyElseHolding(Badge2026 one, Badge2026 andTheOther, Guid leavingOut)
    {
        var holders = MeasuredFor(andTheOther).Where(other => other.Measured.IsEarned).Select(other => other.Person).ToHashSet();
        return MeasuredFor(one).Any(other => other.Measured.IsEarned && other.Person != leavingOut && holders.Contains(other.Person));
    }

    private IReadOnlyList<(Guid Person, MeasuredBadge Measured)> MeasuredFor(Badge2026 badge)
    {
        if (!_measured.TryGetValue(badge, out var measured)) _measured[badge] = measured = measuredFor(badge).ToArray();
        return measured;
    }
}

internal readonly record struct BadgeRank(int Place, int People)
{
    public double Worth => -Math.Log10(Place / (double)People);

    public double AheadOf => 1 - Place / (double)People;
}
