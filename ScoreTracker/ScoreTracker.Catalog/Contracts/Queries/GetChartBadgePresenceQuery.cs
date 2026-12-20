using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartBadgePresenceQuery(IReadOnlyList<Guid> ChartIds, MixEnum Mix)
    : IQuery<IReadOnlyDictionary<Guid, IReadOnlyList<ChartBadgePresenceRecord>>>;
