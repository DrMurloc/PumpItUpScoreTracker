using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal sealed record Recap(Guid UserId, RecapSummary Summary, RecapDeck Deck);
