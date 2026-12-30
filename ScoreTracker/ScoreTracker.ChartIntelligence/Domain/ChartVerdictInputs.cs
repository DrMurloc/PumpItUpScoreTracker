using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Domain;

[ExcludeFromCodeCoverage]
internal sealed record ChartVerdictInputs(
    TierListCategory? PassTier,
    TierListCategory? ScoreTier,
    IReadOnlyDictionary<ParagonLevel, double>? LetterPercentiles,
    IReadOnlyList<LevelAverage> ScoreAverageByLevel,
    IReadOnlyList<LevelPasses> PassCountByLevel,
    IReadOnlyList<PhoenixPlate> ClearPlates,
    int? MedianClearScore,
    int ScoresTracked,
    int PassCount,
    IReadOnlyDictionary<string, BadgeEvidence> BadgeWeights,
    double? TensionFraction,
    MixEnum CurrentMix,
    MixEnum DebutMix,
    IReadOnlyList<MixLevel> MixLevels,
    CruxEvidence? Crux = null,
    IReadOnlyDictionary<MixEnum, VersionStamp>? MixReleases = null,
    IReadOnlyList<PhoenixScore>? PassingScores = null);

[ExcludeFromCodeCoverage]
internal sealed record BadgeEvidence(string Badge, string DisplayName, double Coverage);

[ExcludeFromCodeCoverage]
internal sealed record CruxEvidence(
    IReadOnlyList<BadgeEvidence> Badges,
    double? Peakiness,
    double Position,
    double DurationSeconds);

[ExcludeFromCodeCoverage]
internal sealed record LevelAverage(int Level, double AverageScore);

[ExcludeFromCodeCoverage]
internal sealed record LevelPasses(int Level, int Passes);

[ExcludeFromCodeCoverage]
internal sealed record MixLevel(MixEnum Mix, int Level, VersionStamp? AddedIn = null);
