namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapDeck(IReadOnlyList<PlainFacts> Facts)
{
    public CoverSlide? Cover { get; init; }

    public GoodbyeSlide? Goodbye { get; init; }

    public YearSlide? Year { get; init; }

    public TypeSlide? Type { get; init; }

    public EarlySlide? Early { get; init; }

    public CardSlide? Card { get; init; }

    public IEnumerable<Guid> EverybodyInIt()
    {
        return new[] { Year?.Known, Type?.Known }.OfType<IReadOnlyList<Guid>>().SelectMany(people => people);
    }
}
