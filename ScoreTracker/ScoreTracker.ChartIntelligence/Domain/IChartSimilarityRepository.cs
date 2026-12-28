using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal interface IChartSimilarityRepository
{
    Task ReplaceEdges(MixEnum mix, IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> edgesByChart,
        DateTimeOffset computedAt, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChartSimilarityEdge>> GetEdges(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken);
}
