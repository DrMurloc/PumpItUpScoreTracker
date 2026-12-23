using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerStandingsQuery(MixEnum Mix, Guid UserId) : IQuery<PlayerStandings>;
