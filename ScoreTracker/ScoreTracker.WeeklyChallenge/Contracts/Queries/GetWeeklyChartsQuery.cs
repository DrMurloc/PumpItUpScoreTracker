using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetWeeklyChartsQuery(MixEnum Mix = MixEnum.Phoenix) : IQuery<IEnumerable<WeeklyTournamentChart>>
{
}
