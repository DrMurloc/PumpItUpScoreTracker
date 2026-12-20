using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

internal interface IChartFolderBaselineRepository
{
    Task ReplaceBaselines(MixEnum mix, IEnumerable<ChartFolderBaseline> baselines,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, ChartFolderBaseline>> GetFolderBaselines(MixEnum mix, ChartType type, int level,
        CancellationToken cancellationToken = default);
}
