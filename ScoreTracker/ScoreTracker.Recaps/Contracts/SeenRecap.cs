namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SeenRecap(Guid PlayerId, bool IsYours, IReadOnlyDictionary<Guid, RecapPerson> People,
    RecapDeck? Deck)
{
    public DateOnly WorkedOutOn { get; init; }

    public bool IsFinal { get; init; }
}
