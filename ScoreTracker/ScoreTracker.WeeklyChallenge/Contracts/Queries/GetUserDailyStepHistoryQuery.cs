using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUserDailyStepHistoryQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix, int Take = 14)
    : IQuery<IEnumerable<DailyStepHistoryRecord>>;
