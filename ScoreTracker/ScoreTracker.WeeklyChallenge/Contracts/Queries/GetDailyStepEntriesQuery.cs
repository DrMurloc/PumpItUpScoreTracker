using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetDailyStepEntriesQuery(MixEnum Mix = MixEnum.Phoenix)
    : IQuery<IEnumerable<DailyStepEntry>>
{
}
