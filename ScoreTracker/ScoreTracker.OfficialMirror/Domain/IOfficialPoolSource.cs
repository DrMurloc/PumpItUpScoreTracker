using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialPoolSource
{
    Task<IReadOnlyList<OfficialPricedPool>> GetPricedPools(MixEnum mix, CancellationToken cancellationToken);
}

internal sealed record OfficialPricedPool(int OfficialPlayerId, IReadOnlyList<OfficialPricedChart> Charts);

internal sealed record OfficialPricedChart(Guid ChartId, ChartType ChartType, double Value);
