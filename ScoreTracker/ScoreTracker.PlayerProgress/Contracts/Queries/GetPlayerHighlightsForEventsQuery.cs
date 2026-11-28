namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerHighlightsForEventsQuery(IReadOnlyCollection<Guid> EventIds)
    : IQuery<IEnumerable<PlayerHighlightRecord>>;
