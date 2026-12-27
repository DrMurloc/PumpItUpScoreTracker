using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record Badge(Badge2026 Key, Bar Bar, Func<PlayersYear, Measure?>? MeasureOf)
{
    private readonly Func<OneOfTheCrowd, Measure?>? _measureAmongOthers;

    public Badge(Badge2026 key, Bar bar, Func<OneOfTheCrowd, Measure?> amongOthers) : this(key, bar, (Func<PlayersYear, Measure?>?)null)
    {
        _measureAmongOthers = amongOthers;
    }

    public bool IsAmongOthers => _measureAmongOthers != null;

    public MeasuredBadge? Of(PlayersYear year)
    {
        return MeasureOf == null ? Of(year.InTheCrowd) : Measured(MeasureOf(year));
    }

    public MeasuredBadge? Of(OneOfTheCrowd who)
    {
        return Measured(_measureAmongOthers!(who));
    }

    private MeasuredBadge? Measured(Measure? measured)
    {
        return measured is { } measure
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
