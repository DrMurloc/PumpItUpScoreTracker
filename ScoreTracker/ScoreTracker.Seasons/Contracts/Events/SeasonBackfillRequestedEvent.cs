using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record SeasonBackfillRequestedEvent(SeasonId Season, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
