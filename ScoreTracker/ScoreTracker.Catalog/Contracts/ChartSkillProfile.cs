namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartSkillProfile(
    Guid ChartId,
    int? DataVersion,
    double? Nps,
    double? DifficultyPrediction,
    double? SustainTimeSeconds,
    double? TimeUnderTensionSeconds,
    bool? LastSegmentIsPeak,
    IReadOnlyList<ChartSkillCoverage> Skills,
    IReadOnlyList<ChartRarePattern> RarePatterns);

[ExcludeFromCodeCoverage]
public sealed record ChartSkillCoverage(
    string Name,
    double? Fraction,
    int? Top3Rank,
    int? PracticeRank,
    bool InLastSegment);

[ExcludeFromCodeCoverage]
public sealed record ChartRarePattern(string Name, int Count);
