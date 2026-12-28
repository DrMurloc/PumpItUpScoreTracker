using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SeenRecap(Guid PlayerId, bool IsYours, IReadOnlyDictionary<Guid, RecapPerson> People,
    RecapDeck? Deck)
{
    public InPlaceOfARecap? InItsPlace { get; init; }

    public bool IsPrivate { get; init; }

    public bool IsSeenBySomebodySignedIn { get; init; }

    public DateOnly WorkedOutOn { get; init; }

    public bool IsFinal { get; init; }

    public RecapShared Shared { get; init; } = new(0);

    public IReadOnlyDictionary<Guid, RecapSummary> Summaries { get; init; } = new Dictionary<Guid, RecapSummary>();

    public IReadOnlyDictionary<Guid, string> Communities { get; init; } = new Dictionary<Guid, string>();

    public IReadOnlyList<RecapPerson> NamesInFirst { get; init; } = Array.Empty<RecapPerson>();

    public SeenRecap ForAStranger()
    {
        return this with
        {
            IsYours = false, IsSeenBySomebodySignedIn = false,
            People = new Dictionary<Guid, RecapPerson> { [PlayerId] = People[PlayerId] },
            Communities = new Dictionary<Guid, string>()
        };
    }

    public IReadOnlyList<MixEnum> MixesOfItsCharts()
    {
        return Deck?.MixesOfItsCharts()
            ?? (InItsPlace is InPlaceOfARecap.NothingThisYear { Hardest: { } hardest } ? [hardest.Mix] : []);
    }
}
