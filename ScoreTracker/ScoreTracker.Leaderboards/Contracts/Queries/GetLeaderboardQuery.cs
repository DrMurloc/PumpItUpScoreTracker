using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLeaderboardQuery(
    MixEnum Mix,
    LeaderboardKind? Board = null,
    LeaderboardFilter? Filter = null,
    string? Find = null,
    int Page = 1) : IQuery<LeaderboardPage>;
