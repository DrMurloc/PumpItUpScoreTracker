using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record Deed
{
    public Chart? Chart { get; init; }

    public DateOnly? Day { get; init; }

    public int? Number { get; init; }

    public int? Of { get; init; }

    public int? Score { get; init; }

    public Folder? Folder { get; init; }

    public Name? Artist { get; init; }

    public Name? Title { get; init; }

    public IReadOnlyList<Guid>? InCommunities { get; init; }

    public static Deed With(PlayersYear year, RecapPlay play)
    {
        return new Deed
        {
            Chart = play.Chart, Day = play.HasADate ? year.Clock.DayOf(play.At) : null
        };
    }

    public double ShareOfThemAll()
    {
        return Number!.Value / (double)Of!.Value;
    }

    public Achieved InNumbers()
    {
        return new Achieved(Chart?.Id, Number, Of, Score) { InCommunities = InCommunities };
    }
}
