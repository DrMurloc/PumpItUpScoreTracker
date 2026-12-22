namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record ChartFirsts(Guid UserId, int Firsts, int ChartsPlayed, int ChartsThatCount);
