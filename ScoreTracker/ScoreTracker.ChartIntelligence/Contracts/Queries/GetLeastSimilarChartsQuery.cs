using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLeastSimilarChartsQuery(Guid ChartId, MixEnum Mix = MixEnum.Phoenix, int Count = 6)
    : IQuery<IReadOnlyList<ChartSimilarityRecord>>;
