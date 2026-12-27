using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Domain;

internal sealed record WorkedOut(Guid UserId, TheirPart? Part, Recap? Recap, bool IsCompared);
