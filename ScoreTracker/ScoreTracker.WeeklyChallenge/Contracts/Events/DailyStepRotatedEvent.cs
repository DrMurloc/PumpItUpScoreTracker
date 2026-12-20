using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record DailyStepRotatedEvent(
        MixEnum Mix,
        Guid FinishedChartId,
        DateTimeOffset FinishedForDate,
        bool FinishedIsLimbo,
        IReadOnlyList<DailyStepResult> FinishedPlacements);
}
