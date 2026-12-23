using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record StoredScoresChangedEvent(Guid UserId, MixEnum Mix);
