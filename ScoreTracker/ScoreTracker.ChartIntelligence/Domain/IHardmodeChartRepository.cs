using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal interface IHardmodeChartRepository
{
    Task Replace(MixEnum mix, IReadOnlyCollection<HardmodeChartRecord> charts,
        IReadOnlyCollection<HardmodeChartRecord> mostHeld, DateTimeOffset computedAt,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<HardmodeChartRecord>> Get(MixEnum mix, CancellationToken cancellationToken);

    Task<IReadOnlyList<HardmodeChartRecord>> GetMostHeld(MixEnum mix, CancellationToken cancellationToken);
}
