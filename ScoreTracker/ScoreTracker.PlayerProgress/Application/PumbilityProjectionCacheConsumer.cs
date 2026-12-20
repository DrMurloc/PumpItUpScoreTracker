using MassTransit;
using MediatR;
using ScoreTracker.Domain.Events;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed class PumbilityProjectionCacheConsumer :
        IConsumer<PlayerScoresUpdatedEvent>,
        IConsumer<PlayerScoreDataDeletedEvent>,
        INotificationHandler<PlayerStatsUpdatedEvent>
    {
        private readonly PumbilityProjectionCache _cache;

        public PumbilityProjectionCacheConsumer(PumbilityProjectionCache cache)
        {
            _cache = cache;
        }

        public Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
        {
            _cache.Evict(context.Message.UserId, context.Message.Mix);
            return Task.CompletedTask;
        }

        public Task Consume(ConsumeContext<PlayerScoresUpdatedEvent> context)
        {
            _cache.Evict(context.Message.UserId, context.Message.Mix);
            return Task.CompletedTask;
        }

        public Task Handle(PlayerStatsUpdatedEvent notification, CancellationToken cancellationToken)
        {
            _cache.Evict(notification.UserId, notification.Mix);
            return Task.CompletedTask;
        }
    }
}
