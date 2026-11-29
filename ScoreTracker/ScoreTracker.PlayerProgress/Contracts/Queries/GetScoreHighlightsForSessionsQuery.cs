using MediatR;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScoreHighlightsForSessionsQuery(Guid UserId, IReadOnlyCollection<Guid> SessionIds)
    : IQuery<IEnumerable<ScoreHighlightRecord>>;
