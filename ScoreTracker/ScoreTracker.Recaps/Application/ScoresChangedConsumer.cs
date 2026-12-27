using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class ScoresChangedConsumer(BusyPlayers busyPlayers, IRecapRepository recaps, IMessageScheduler scheduler,
        IDateTimeOffsetAccessor dateTime)
    : IConsumer<StoredScoresChangedEvent>,
        IConsumer<ScoreHighlightsCapturedEvent>,
        IConsumer<ScoreSessionUndoneEvent>,
        IConsumer<PlayerScoreDataDeletedEvent>
{
    private static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(30);

    public Task Consume(ConsumeContext<StoredScoresChangedEvent> context)
    {
        return WaitForQuiet(context.Message.UserId, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<ScoreHighlightsCapturedEvent> context)
    {
        return WaitForQuiet(context.Message.UserId, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<ScoreSessionUndoneEvent> context)
    {
        return recaps.MarkAsBehind(context.Message.UserId, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        return context.Message is { BestScores: false, PlayHistory: false }
            ? Task.CompletedTask
            : recaps.MarkAsBehind(context.Message.UserId, context.CancellationToken);
    }

    private async Task WaitForQuiet(Guid userId, CancellationToken cancellationToken)
    {
        var now = dateTime.Now;
        if (RecapEditions.All.All(edition => edition.IsFinalAt(now))) return;

        var quietAt = now + QuietTime;
        if (busyPlayers.StartWaiting(userId, quietAt))
            await scheduler.SchedulePublish(quietAt.UtcDateTime, new RecapSaga.WorkOutOnceQuietCommand(userId), cancellationToken);
    }
}
