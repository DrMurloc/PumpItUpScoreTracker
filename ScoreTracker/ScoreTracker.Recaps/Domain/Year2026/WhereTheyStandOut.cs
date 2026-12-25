using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class WhereTheyStandOut
{
    public WhereTheyStandOut(TheirYear year)
    {
        Person = year.Year.Person;
        HasFiftyPlays = year.Year.HasFiftyPlays;
        PlayedPhoenix = year.Phoenix.Plays.Count > 0;
        FirstOnRise = year.FirstOnRise;
        By = KindsOfYear.TrueFor(year);
    }

    public Guid Person { get; }

    public bool HasFiftyPlays { get; }

    public bool PlayedPhoenix { get; }

    public DateTimeOffset? FirstOnRise { get; }

    public IReadOnlyDictionary<KindOfYear2026, (double, double)> By { get; }
}
