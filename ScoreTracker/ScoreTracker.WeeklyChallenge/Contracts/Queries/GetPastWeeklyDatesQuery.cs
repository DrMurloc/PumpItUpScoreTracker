using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPastWeeklyDatesQuery(MixEnum Mix = MixEnum.Phoenix) : IQuery<IEnumerable<DateTimeOffset>>
{
}
