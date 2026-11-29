using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetDailyStepBoardQuery(MixEnum Mix, Guid? UserId = null) : IQuery<DailyStepBoardView?>;
