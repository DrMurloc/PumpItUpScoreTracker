using ScoreTracker.Domain.Records;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartScoreJourneyQuery(Guid ChartId, Guid? UserId = null)
    : IQuery<IEnumerable<ScoreJournalEntry>>
{
}
