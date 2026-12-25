using MassTransit;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Application;

internal sealed class ScoresChangedConsumer(BusyPlayers busyPlayers, IMessageScheduler scheduler, IDateTimeOffsetAccessor dateTime)
    : IConsumer<StoredScoresChangedEvent>,
        IConsumer<ScoreHighlightsCapturedEvent>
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

    private async Task WaitForQuiet(Guid userId, CancellationToken cancellationToken)
    {
        var now = dateTime.Now;
        if (RecapEditions.All.All(edition => edition.IsFinalAt(now))) return;

        var quietAt = now + QuietTime;
        if (busyPlayers.StartWaiting(userId, quietAt))
            await scheduler.SchedulePublish(quietAt.UtcDateTime, new RecapSaga.WorkOutOnceQuietCommand(userId), cancellationToken);
    }
}
