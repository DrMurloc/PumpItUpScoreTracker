using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerBoards(
    IReadOnlyList<PlayerBoards.WeeklyChart> WeeklyCharts,
    IReadOnlyList<PlayerBoards.DailyStep> DailySteps)
{
    public static readonly PlayerBoards None = new(Array.Empty<WeeklyChart>(), Array.Empty<DailyStep>());

    [ExcludeFromCodeCoverage]
    public sealed record WeeklyChart(DateOnly Week, Guid ChartId, PhoenixScore Score, int Place, int Players,
        bool IsRunning);

    [ExcludeFromCodeCoverage]
    public sealed record DailyStep(DateOnly Day, Guid ChartId, PhoenixScore Score, int Place, int Players,
        bool IsRunning, bool IsLimbo);
}
