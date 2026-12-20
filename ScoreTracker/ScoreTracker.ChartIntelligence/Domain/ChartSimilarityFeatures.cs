using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Domain;

[ExcludeFromCodeCoverage]
internal sealed record ChartSimilarityFeatures(
    Guid ChartId,
    Name SongName,
    int Level,
    IReadOnlyDictionary<string, double> BadgeCoverage,
    double? Nps,
    double? SustainFraction,
    double? BurstFraction,
    double? ScoringLevel = null);
