using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLeaderboardsOverviewQuery(MixEnum Mix) : IQuery<LeaderboardsOverview>;
