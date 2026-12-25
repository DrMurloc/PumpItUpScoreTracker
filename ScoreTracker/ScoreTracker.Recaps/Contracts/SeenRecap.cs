namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SeenRecap(Guid PlayerId, bool IsYours, IReadOnlyDictionary<Guid, RecapPerson> People,
    RecapDeck? Deck)
{
    public DateOnly WorkedOutOn { get; init; }

    public bool IsFinal { get; init; }

    public RecapShared Shared { get; init; } = new(0);

    public IReadOnlyDictionary<Guid, RecapSummary> Summaries { get; init; } = new Dictionary<Guid, RecapSummary>();

    public IReadOnlyDictionary<Guid, string> Communities { get; init; } = new Dictionary<Guid, string>();
}
