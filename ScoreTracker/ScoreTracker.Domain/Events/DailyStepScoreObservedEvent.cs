using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record DailyStepScoreObservedEvent(
    Guid UserId,
    MixEnum Mix,
    Guid ChartId,
    int BestScore,
    string? BestPlate,
    bool BestIsBroken,
    int? LowestPassScore,
    string? LowestPassPlate);
