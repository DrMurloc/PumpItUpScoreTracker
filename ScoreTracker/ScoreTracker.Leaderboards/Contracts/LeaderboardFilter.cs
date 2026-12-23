using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

public enum LeaderboardCrowd
{
    Everyone,
    Rivals,
    Country,
    Community
}

[ExcludeFromCodeCoverage]
public sealed record LeaderboardFilter(LeaderboardCrowd Crowd, Name? Community = null)
{
    public static LeaderboardFilter Everyone { get; } = new(LeaderboardCrowd.Everyone);
}
