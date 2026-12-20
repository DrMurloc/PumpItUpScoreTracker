using MediatR;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerMilestonesForSessionsQuery(Guid UserId, IReadOnlyCollection<Guid> SessionIds)
    : IQuery<IEnumerable<PlayerMilestoneRecord>>;
