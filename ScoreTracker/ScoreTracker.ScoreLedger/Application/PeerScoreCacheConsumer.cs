using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.ScoreLedger.Infrastructure;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class PeerScoreCacheConsumer :
    IConsumer<PlayerScoresUpdatedEvent>,
    IConsumer<PlayerScoreDataDeletedEvent>
{
    private readonly PeerScoreStore _store;

    public PeerScoreCacheConsumer(PeerScoreStore store)
    {
        _store = store;
    }

    public Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        _store.Evict(context.Message.UserId, context.Message.Mix);
        return Task.CompletedTask;
    }

    public Task Consume(ConsumeContext<PlayerScoresUpdatedEvent> context)
    {
        _store.Evict(context.Message.UserId, context.Message.Mix);
        return Task.CompletedTask;
    }
}
