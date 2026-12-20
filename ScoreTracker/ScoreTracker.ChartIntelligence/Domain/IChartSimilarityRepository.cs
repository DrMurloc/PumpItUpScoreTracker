using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal interface IChartSimilarityRepository
{
    Task ReplaceEdges(MixEnum mix, Guid chartId, IReadOnlyList<ChartSimilarityEdge> edges,
        DateTimeOffset computedAt, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChartSimilarityEdge>> GetEdges(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken);
}
