namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapDeck(IReadOnlyList<PlainFacts> Facts);
