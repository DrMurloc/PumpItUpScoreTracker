namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSessionContainingQuery(Guid UserId, Guid SessionId)
    : IQuery<RecentSessionsPage.SessionGroup?>;
