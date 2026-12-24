namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapDeck(IReadOnlyList<PlainFacts> Facts)
{
    public CoverSlide? Cover { get; init; }

    public GoodbyeSlide? Goodbye { get; init; }
}
