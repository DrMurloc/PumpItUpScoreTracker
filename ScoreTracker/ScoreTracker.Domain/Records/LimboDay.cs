namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record LimboDay(Guid ChartId, DateTimeOffset ForDate);
