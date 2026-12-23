using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record WeekEntry(
    Guid UserId,
    DateOnly Week,
    bool IsLive,
    Guid ChartId,
    PhoenixScore Score,
    PhoenixPlate? Plate,
    bool IsBroken);
