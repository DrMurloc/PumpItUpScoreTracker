using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Domain;

internal sealed record KnownPlayer(TheirPart? Part, RecapSummary? Summary, DateTimeOffset WorkedOutAt, int? MadeBy, bool IsCompared);
