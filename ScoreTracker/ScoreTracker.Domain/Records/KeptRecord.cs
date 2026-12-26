using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public readonly record struct KeptRecord(
    Guid UserId,
    MixEnum Mix,
    Guid ChartId,
    int? Score,
    PhoenixPlate? Plate,
    bool IsBroken,
    DateTimeOffset RecordedAt)
{
    public string? Source { get; init; }
}
