using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RotateWeeklyChartsCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
