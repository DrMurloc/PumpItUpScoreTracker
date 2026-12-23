using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record DayEntry(
    Guid UserId,
    DateOnly Day,
    bool IsLive,
    bool IsLimbo,
    Guid ChartId,
    PhoenixScore Score,
    PhoenixPlate? Plate,
    bool IsBroken);
