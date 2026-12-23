using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record ChallengeEntriesChangedEvent(Guid UserId, MixEnum Mix);
