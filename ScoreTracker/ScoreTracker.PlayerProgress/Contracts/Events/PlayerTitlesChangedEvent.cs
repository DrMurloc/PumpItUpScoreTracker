using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record PlayerTitlesChangedEvent(Guid UserId, MixEnum Mix);
