using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartStageBreaksQuery(Guid ChartId, MixEnum Mix, Guid? ViewerId = null)
    : IQuery<ChartStageBreaksRecord>;
