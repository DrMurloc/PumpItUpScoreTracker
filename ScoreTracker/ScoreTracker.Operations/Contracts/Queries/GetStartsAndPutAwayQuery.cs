namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetStartsAndPutAwayQuery(DateTimeOffset Since) : IQuery<StartsAndPutAwayRecord>;
