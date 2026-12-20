namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record DueScoreBatch(Guid UserId, PendingScoreBatch Batch)
{
}
