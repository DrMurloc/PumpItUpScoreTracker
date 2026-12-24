namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public readonly record struct EarlierPass(Guid UserId, Guid ChartId, int? BestScore);
