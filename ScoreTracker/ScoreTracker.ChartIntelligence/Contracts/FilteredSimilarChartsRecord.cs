namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public sealed record FilteredSimilarChartsRecord(
    IReadOnlyList<ChartSimilarityRecord> Matches,
    int ChartsCompared);
