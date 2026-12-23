namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record ChartPlacement(Guid UserId, Guid ChartId, int Place, int Players);
