using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLowestPassingScoresQuery(Guid ChartId, MixEnum Mix, int Limit = 100)
    : IQuery<IEnumerable<UserPhoenixScore>>
{
}
