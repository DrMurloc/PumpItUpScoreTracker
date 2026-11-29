using MediatR;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRecentSessionsQuery(Guid UserId, int Page = 1, int PageSize = 10,
    DateTimeOffset? Before = null) : IQuery<RecentSessionsPage>
{
    public const int MaxPageSize = 50;
}
