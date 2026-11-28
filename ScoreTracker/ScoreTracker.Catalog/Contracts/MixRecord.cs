using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixRecord(
    MixEnum Mix,
    string Name,
    string DisplayName,
    int SortOrder,
    bool IsPrimary,
    bool UsesLegacyScoring);
