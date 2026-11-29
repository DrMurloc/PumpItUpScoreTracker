using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record DailyStepHistoryRecord(
    DateTimeOffset ForDate,
    Guid ChartId,
    bool IsLimbo,
    int Place,
    int TotalPlayers,
    PhoenixScore Score,
    PhoenixPlate? Plate,
    bool IsBroken);
