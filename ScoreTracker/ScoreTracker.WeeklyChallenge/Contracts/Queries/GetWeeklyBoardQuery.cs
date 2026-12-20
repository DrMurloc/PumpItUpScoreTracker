using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetWeeklyBoardQuery(
    MixEnum Mix,
    DateTimeOffset? WeekStart = null,
    Guid? UserId = null,
    IReadOnlyList<Guid>? OnlyUserIds = null) : IQuery<WeeklyBoardView>;
