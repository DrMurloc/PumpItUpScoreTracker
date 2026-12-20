namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record DailyStepBoard(Guid ChartId, DateTimeOffset ForDate, bool IsLimbo,
    DateTimeOffset ExpirationDate);
