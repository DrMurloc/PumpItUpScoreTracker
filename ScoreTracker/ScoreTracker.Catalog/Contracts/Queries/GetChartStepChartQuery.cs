using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartStepChartQuery(Guid ChartId, MixEnum Mix) : IQuery<ChartStepChartRecord?>;
