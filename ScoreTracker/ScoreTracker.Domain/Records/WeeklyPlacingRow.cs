namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record WeeklyPlacingRow(
    Guid UserId,
    Guid ChartId,
    DateTimeOffset ObtainedDate,
    int Place,
    int Score,
    bool IsBroken,
    bool WasWithinRange,
    double CompetitiveLevel);
