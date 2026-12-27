using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal sealed record KeptRecap(RecapSummary Summary, RecapDeck Deck, RecapShared Shared, DateTimeOffset WorkedOutAt, bool IsUpToDate);
