using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.CommunityTools.Contracts.Messages;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class WebhookMaintenanceSaga :
    IConsumer<RetryDueWebhookDeliveriesCommand>,
    IConsumer<PruneWebhookDeliveriesCommand>
{
    private const int BatchSize = 200;

    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IWebhookDeliveryRepository _deliveries;
    private readonly IWebhookDeliveryDispatcher _dispatcher;
    private readonly ILogger<WebhookMaintenanceSaga> _logger;

    public WebhookMaintenanceSaga(IWebhookDeliveryRepository deliveries,
        IWebhookDeliveryDispatcher dispatcher, IDateTimeOffsetAccessor dateTime,
        ILogger<WebhookMaintenanceSaga> logger)
    {
        _deliveries = deliveries;
        _dispatcher = dispatcher;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<RetryDueWebhookDeliveriesCommand> context)
    {
        var now = _dateTime.Now;
        var claimUntil = now + TimeSpan.FromSeconds(BatchSize * 10 + 60);
        var due = await _deliveries.GetDue(now, BatchSize, claimUntil, context.CancellationToken);
        foreach (var delivery in due)
            try
            {
                await _dispatcher.Attempt(delivery.Id, context.CancellationToken);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Retry failed for delivery {DeliveryId}", delivery.DeliveryId);
            }
    }

    public async Task Consume(ConsumeContext<PruneWebhookDeliveriesCommand> context)
    {
        var now = _dateTime.Now;
        await _deliveries.Prune(now - WebhookRetention.Bodies, now - WebhookRetention.Metadata,
            context.CancellationToken);
    }
}
