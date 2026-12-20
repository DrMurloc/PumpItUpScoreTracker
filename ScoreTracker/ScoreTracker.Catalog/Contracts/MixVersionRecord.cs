using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixVersionRecord(
    MixEnum Mix,
    string Name,
    DateOnly? ReleaseDate,
    int SortOrder,
    int ChartCount,
    int DebutCount = 0);
