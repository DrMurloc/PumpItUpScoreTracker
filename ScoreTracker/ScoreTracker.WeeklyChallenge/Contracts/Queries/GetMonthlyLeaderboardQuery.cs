using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMonthlyLeaderboardQuery(
    MixEnum Mix,
    DateTimeOffset? AnchorWeek = null,
    ChartType? Type = null,
    IReadOnlyList<Guid>? OnlyUserIds = null) : IQuery<MonthlyLeaderboardView>;
