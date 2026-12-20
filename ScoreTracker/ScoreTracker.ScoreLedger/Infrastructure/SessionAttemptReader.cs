using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class SessionAttemptReader(IMediator mediator) : IScoreAttemptReader
{
    public Task<IReadOnlyDictionary<Guid, int>> GetSessionAttemptCounts(Guid userId, Guid sessionId,
        IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken)
    {
        return mediator.Send(new GetSessionAttemptCountsQuery(userId, sessionId, chartIds), cancellationToken);
    }
}
