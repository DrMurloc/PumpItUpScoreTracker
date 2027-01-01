using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMostPlayedChartQuery(IReadOnlyCollection<Guid> ChartIds, MixEnum Mix) : IQuery<MostPlayedChart?>;
