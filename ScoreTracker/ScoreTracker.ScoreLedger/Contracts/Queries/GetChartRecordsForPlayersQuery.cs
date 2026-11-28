using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartRecordsForPlayersQuery(MixEnum Mix, Guid ChartId, IReadOnlyCollection<Guid> UserIds)
    : IQuery<IReadOnlyList<PlayerChartRecord>>;
