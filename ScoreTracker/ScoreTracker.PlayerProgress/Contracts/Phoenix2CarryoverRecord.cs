using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record Phoenix2CarryoverRecord(
    double Projected,
    double Bar,
    int ScoredHere,
    int NotYetScored,
    IReadOnlyList<ProjectedTitle> ProjectedTitles,
    int SinglesInPool,
    int DoublesInPool,
    int Phoenix1SinglesInPool,
    int Phoenix1DoublesInPool,
    IReadOnlyList<CarryoverEntry> Entries,
    IReadOnlyList<CarryoverEntry> Candidates);

[ExcludeFromCodeCoverage]
public sealed record ProjectedTitle(PumbilityPool Pool, double Value, string? Title, int? Next);

[ExcludeFromCodeCoverage]
public sealed record CarryoverEntry(int Place, Guid ChartId, PhoenixScore Phoenix1Score,
    PhoenixLetterGrade Phoenix1Grade, double Phoenix2Value, PhoenixScore? Phoenix2Score, bool AvailableInPhoenix2,
    PhoenixPlate? Phoenix1Plate = null);
