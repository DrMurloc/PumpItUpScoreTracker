using ScoreTracker.SharedKernel.Messaging;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartIdentityQuery(IReadOnlyList<Guid> ChartIds, MixEnum Mix)
    : IQuery<IReadOnlyDictionary<Guid, ChartIdentityRecord>>;
