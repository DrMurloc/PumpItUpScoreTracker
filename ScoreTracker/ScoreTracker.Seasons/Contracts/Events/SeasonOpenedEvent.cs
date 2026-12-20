using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record SeasonOpenedEvent(SeasonId Season, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
