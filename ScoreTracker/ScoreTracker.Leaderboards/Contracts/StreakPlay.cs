using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record StreakPlay(Guid ChartId, PhoenixScore Score);
