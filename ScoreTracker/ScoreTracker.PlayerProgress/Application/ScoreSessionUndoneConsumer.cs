using MassTransit;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.Domain.Events;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class ScoreSessionUndoneConsumer : IConsumer<ScoreSessionUndoneEvent>
{
    private readonly IPlayerScoreDataRepository _data;

    public ScoreSessionUndoneConsumer(IPlayerScoreDataRepository data)
    {
        _data = data;
    }

    public Task Consume(ConsumeContext<ScoreSessionUndoneEvent> context)
    {
        return _data.DeleteForSession(context.Message.UserId, context.Message.SessionId,
            context.CancellationToken);
    }
}
