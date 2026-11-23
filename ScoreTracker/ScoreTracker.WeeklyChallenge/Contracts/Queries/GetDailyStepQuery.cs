using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetDailyStepQuery(MixEnum Mix = MixEnum.Phoenix) : IQuery<DailyStepBoard?>
{
}
