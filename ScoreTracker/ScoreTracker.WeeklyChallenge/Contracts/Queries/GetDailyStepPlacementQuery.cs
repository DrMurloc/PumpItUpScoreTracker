using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetDailyStepPlacementQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix)
    : IQuery<DailyStepPlacement?>
{
}
