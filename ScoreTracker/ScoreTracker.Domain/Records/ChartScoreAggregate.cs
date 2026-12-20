namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record ChartScoreAggregate(Guid ChartId, int Count, int PassCount = 0, int PgCount = 0)
    {
    }
}
