namespace ScoreTracker.ScoreLedger.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record OverdueScoreBatchesFlushedEvent(DateTimeOffset FlushedAt)
{
}
