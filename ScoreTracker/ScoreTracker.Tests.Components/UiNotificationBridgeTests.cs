using System;
using System.Linq;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class UiNotificationBridgeTests
{
    [Fact]
    public void TheHostAssemblyScanPicksUpEveryBridgeConsumer()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddConsumers(typeof(ScoreHighlightsCapturedUiBridge).Assembly);
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        var registered = services.Select(d => d.ServiceType).ToHashSet();

        Assert.Contains(typeof(ScoreHighlightsCapturedUiBridge), registered);
    }

    [Fact]
    public async Task CaptureIsBridgedToTheUserWhoseSessionItIs()
    {
        var userId = Guid.NewGuid();
        var hub = new Mock<IUiNotificationHub>();
        var context = new Mock<ConsumeContext<ScoreHighlightsCapturedEvent>>();
        context.SetupGet(c => c.Message).Returns(ScoreHighlightsCapturedEvent.Create(
            DateTimeOffset.UtcNow, userId, MixEnum.Phoenix2, Guid.NewGuid(),
            Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
            Array.Empty<PlayerMilestoneRecord>(),
            Array.Empty<TitleProgressDelta>()));

        await new ScoreHighlightsCapturedUiBridge(hub.Object).Consume(context.Object);

        hub.Verify(h => h.PublishAsync(UiTopics.User(userId),
            It.IsAny<ScoreHighlightsCapturedEvent>()), Times.Once);
    }
}
