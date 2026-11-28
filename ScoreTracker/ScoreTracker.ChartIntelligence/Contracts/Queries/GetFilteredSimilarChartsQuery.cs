using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetFilteredSimilarChartsQuery(
    Guid ChartId,
    MixEnum Mix = MixEnum.Phoenix,
    int? MinLevel = null,
    int? MaxLevel = null,
    double? MinScoringLevel = null,
    double? MaxScoringLevel = null,
    decimal? MinBpm = null,
    decimal? MaxBpm = null,
    double? MinNps = null,
    double? MaxNps = null) : IQuery<FilteredSimilarChartsRecord>;
