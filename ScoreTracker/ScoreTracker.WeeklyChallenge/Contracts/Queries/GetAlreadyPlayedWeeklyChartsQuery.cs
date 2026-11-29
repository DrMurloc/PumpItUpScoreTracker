using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetAlreadyPlayedWeeklyChartsQuery(MixEnum Mix = MixEnum.Phoenix) : IQuery<IEnumerable<Guid>>
{
}
