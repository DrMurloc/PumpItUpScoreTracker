using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerMilestonesQuery(Guid UserId, MixEnum Mix, DateTimeOffset Since, DateTimeOffset Until)
    : IQuery<IEnumerable<PlayerMilestoneRecord>>;
