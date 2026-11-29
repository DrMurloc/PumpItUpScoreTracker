using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartStepAnalysisQuery(Guid ChartId) : IQuery<ChartStepAnalysisRecord?>
{
}
