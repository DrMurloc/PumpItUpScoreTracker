using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSessionAttemptCountsQuery(Guid UserId, Guid SessionId, IReadOnlyList<Guid> ChartIds)
    : IQuery<IReadOnlyDictionary<Guid, int>>;
