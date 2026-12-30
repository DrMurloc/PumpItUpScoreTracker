namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record HasPlayedChartQuery(Guid ChartId) : IQuery<bool>;
