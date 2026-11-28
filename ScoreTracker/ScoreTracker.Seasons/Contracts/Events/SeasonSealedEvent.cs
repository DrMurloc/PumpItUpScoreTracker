using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record SeasonSealedEvent(SeasonId Season, DateTimeOffset SealedAt);
