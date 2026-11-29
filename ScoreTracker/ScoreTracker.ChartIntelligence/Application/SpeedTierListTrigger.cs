using MassTransit;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.ChartIntelligence.Contracts.Messages;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class SpeedTierListTrigger : IConsumer<PiuCenterDataIngestedEvent>
{
    public async Task Consume(ConsumeContext<PiuCenterDataIngestedEvent> context)
    {
        foreach (var mix in context.Message.Mixes)
            await context.Publish(new ProcessSpeedTierListCommand(mix), context.CancellationToken);
    }
}
