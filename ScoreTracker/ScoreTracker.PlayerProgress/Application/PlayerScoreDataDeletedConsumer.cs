using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.PlayerProgress.Domain;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class PlayerScoreDataDeletedConsumer : IConsumer<PlayerScoreDataDeletedEvent>
{
    private readonly IPlayerScoreDataRepository _data;

    public PlayerScoreDataDeletedConsumer(IPlayerScoreDataRepository data)
    {
        _data = data;
    }

    public async Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        var message = context.Message;
        if (message.RatingHistory)
            await _data.DeleteHistory(message.UserId, message.Mix, context.CancellationToken);
        if (message.Highlights)
            await _data.DeleteHighlights(message.UserId, message.Mix, context.CancellationToken);
        if (message.Milestones)
            await _data.DeleteMilestones(message.UserId, message.Mix, context.CancellationToken);
    }
}
