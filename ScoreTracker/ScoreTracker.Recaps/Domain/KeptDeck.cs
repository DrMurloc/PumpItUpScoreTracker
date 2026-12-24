using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal sealed record KeptDeck(RecapDeck Deck, DateTimeOffset WorkedOutAt);
