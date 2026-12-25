using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record Badge(Badge2026 Key, Bar Bar, Func<PlayersYear, Measure?> MeasureOf)
{
    public MeasuredBadge? Of(PlayersYear year)
    {
        return MeasureOf(year) is { } measure
            ? new MeasuredBadge(measure.Value,
                measure.IsEarnedAnotherWay || (measure.HasTheRest && Bar.IsReachedBy(measure.Value)))
            : null;
    }
}

internal readonly record struct Bar(double At, bool IsTheMost)
{
    public static Bar AtLeast(double value)
    {
        return new Bar(value, false);
    }

    public static Bar AtMost(double value)
    {
        return new Bar(value, true);
    }

    public bool IsReachedBy(double value)
    {
        return IsTheMost ? value <= At : value >= At;
    }

    public bool PutsAhead(double value, double other)
    {
        return IsTheMost ? value < other : value > other;
    }
}

internal readonly record struct Measure(double Value, bool HasTheRest = true, bool IsEarnedAnotherWay = false);

internal readonly record struct MeasuredBadge(double Value, bool IsEarned);
