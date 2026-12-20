using ScoreTracker.PlayerProgress.Contracts.Events;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRecentHighlightEventsQuery(DateTimeOffset Since)
    : IQuery<IEnumerable<ScoreHighlightsCapturedEvent>>;
