using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLatestSessionQuery(Guid UserId, MixEnum Mix)
    : IQuery<RecentSessionsPage.SessionGroup?>;
