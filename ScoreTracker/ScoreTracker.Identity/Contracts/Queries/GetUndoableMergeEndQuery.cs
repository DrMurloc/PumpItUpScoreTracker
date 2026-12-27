namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUndoableMergeEndQuery(Guid UserId) : IQuery<DateTimeOffset?>
{
}
