namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record WeeklyBoardChart(DateOnly Week, Guid ChartId);
