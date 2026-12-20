namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartStepAnalysisRecord(
    IReadOnlyList<string> TopSkills,
    IReadOnlyDictionary<string, decimal> BadgeFractions,
    decimal? Nps,
    decimal? SustainTimeSeconds,
    decimal? TimeUnderTensionSeconds,
    decimal? DifficultyPrediction,
    string? ExternalKey,
    ChartCruxRecord? Crux = null,
    ChartGeometryRecord? Geometry = null);

[ExcludeFromCodeCoverage]
public sealed record ChartGeometryRecord(
    decimal? PadShareMid4,
    decimal? PadShareMid6,
    decimal Diagonal,
    decimal SideOn,
    decimal Crossed,
    decimal BracketRowShare);

[ExcludeFromCodeCoverage]
public sealed record ChartCruxRecord(
    IReadOnlyList<string> Badges,
    decimal? Peakiness,
    decimal Position,
    decimal DurationSeconds);
