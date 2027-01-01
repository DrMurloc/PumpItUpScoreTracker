using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Events;
using MassTransit;
using MediatR;
using ScoreTracker.Domain.Events;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Events;

namespace ScoreTracker.Web.Services.UiNotifications;

internal sealed class ImportStatusUiBridge :
    INotificationHandler<ImportStatusUpdatedEvent>,
    INotificationHandler<ImportStatusErrorEvent>
{
    private readonly IUiNotificationHub _hub;

    public ImportStatusUiBridge(IUiNotificationHub hub)
    {
        _hub = hub;
    }

    public Task Handle(ImportStatusUpdatedEvent notification, CancellationToken cancellationToken)
    {
        return _hub.PublishAsync(UiTopics.User(notification.UserId), notification);
    }

    public Task Handle(ImportStatusErrorEvent notification, CancellationToken cancellationToken)
    {
        return _hub.PublishAsync(UiTopics.User(notification.UserId), notification);
    }
}

internal sealed class ImportCheckUiBridge : INotificationHandler<ImportCheckCompletedEvent>
{
    private readonly IUiNotificationHub _hub;

    public ImportCheckUiBridge(IUiNotificationHub hub)
    {
        _hub = hub;
    }

    public Task Handle(ImportCheckCompletedEvent notification, CancellationToken cancellationToken)
    {
        return _hub.PublishAsync(UiTopics.User(notification.UserId), notification);
    }
}

internal sealed class PlayerStatsUiBridge : INotificationHandler<PlayerStatsUpdatedEvent>
{
    private readonly IUiNotificationHub _hub;

    public PlayerStatsUiBridge(IUiNotificationHub hub)
    {
        _hub = hub;
    }

    public Task Handle(PlayerStatsUpdatedEvent notification, CancellationToken cancellationToken)
    {
        return _hub.PublishAsync(UiTopics.User(notification.UserId), notification);
    }
}

public sealed class ScoreHighlightsCapturedUiBridge : IConsumer<ScoreHighlightsCapturedEvent>
{
    private readonly IUiNotificationHub _hub;

    public ScoreHighlightsCapturedUiBridge(IUiNotificationHub hub)
    {
        _hub = hub;
    }

    public Task Consume(ConsumeContext<ScoreHighlightsCapturedEvent> context)
    {
        return _hub.PublishAsync(UiTopics.User(context.Message.UserId), context.Message);
    }
}

internal sealed class DrawUpdatedUiBridge : INotificationHandler<DrawUpdatedEvent>
{
    private readonly IUiNotificationHub _hub;

    public DrawUpdatedUiBridge(IUiNotificationHub hub)
    {
        _hub = hub;
    }

    public Task Handle(DrawUpdatedEvent notification, CancellationToken cancellationToken)
    {
        return Task.WhenAll(_hub.PublishAsync(UiTopics.Draw(notification.Slug), notification),
            _hub.PublishAsync(UiTopics.Draws, notification),
            notification.TournamentId is { } tournament
                ? _hub.PublishAsync(UiTopics.Tournament(tournament), notification)
                : Task.CompletedTask);
    }
}

internal sealed class NewPatchUiBridge(IUiNotificationHub hub) : INotificationHandler<PatchGatheringChangedEvent>
{
    public Task Handle(PatchGatheringChangedEvent notification, CancellationToken cancellationToken) => hub.PublishAsync(UiTopics.NewPatch, notification);
}

internal sealed class StepChartsUiBridge(IUiNotificationHub hub) : INotificationHandler<StepChartsChangedEvent>
{
    public Task Handle(StepChartsChangedEvent notification, CancellationToken cancellationToken) => hub.PublishAsync(UiTopics.StepCharts, notification);
}
