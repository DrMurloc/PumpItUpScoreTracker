using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record ScoreSessionUndoneEvent(Guid UserId, Guid SessionId, MixEnum Mix);
