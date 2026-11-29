using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartMetricsQuery
    : IQuery<IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal>>>;

[ExcludeFromCodeCoverage]
public sealed record GetChartMetricNamesQuery : IQuery<IReadOnlyList<string>>;
