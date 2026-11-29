using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface ILimboChartRepository
{
    Task<IReadOnlySet<Guid>> GetLimboCharts(MixEnum mix, CancellationToken cancellationToken);
}
