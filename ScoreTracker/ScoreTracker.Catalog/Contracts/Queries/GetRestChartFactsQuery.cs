using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRestChartFactsQuery(MixEnum Mix, IReadOnlyList<Guid> ChartIds)
    : IQuery<IReadOnlyList<RestChartFacts>>;
