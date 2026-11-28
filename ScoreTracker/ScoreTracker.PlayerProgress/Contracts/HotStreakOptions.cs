namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HotStreakOptions(
    int PeerPercentile = 80,
    int? LookbackDays = 30,
    bool IncludeOutdatedScores = false);
