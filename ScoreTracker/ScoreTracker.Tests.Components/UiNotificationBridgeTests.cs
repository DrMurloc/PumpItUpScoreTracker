using System;
using System.Linq;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Events;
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

    [Fact]
    [Trait("Verifies", "SPECTATE-006")]
    [Trait("Verifies", "TDRAW-012")]
    public async Task ADrawsChangeGoesToWhoeverWatchesItToItsTournamentAndToTodaysPages()
    {
        var hub = new UiNotificationHub();
        var (slug, tournament, heard) = (Guid.NewGuid(), Guid.NewGuid(), new List<string>());
        Hear(UiTopics.Tournament(tournament), "its tournament");
        Hear(UiTopics.Tournament(Guid.NewGuid()), "another tournament");
        Hear(UiTopics.Draw(slug), "its own");
        Hear(UiTopics.Draw(Guid.NewGuid()), "another");
        Hear(UiTopics.Draws, "today's");

        await new DrawUpdatedUiBridge(hub).Handle(new DrawUpdatedEvent(Guid.NewGuid(), slug), CancellationToken.None);

        Assert.Equal(["its own", "today's"], heard);
        heard.Clear();
        await new DrawUpdatedUiBridge(hub).Handle(new DrawUpdatedEvent(Guid.NewGuid(), slug, tournament), CancellationToken.None);
        Assert.Equal(["its own", "its tournament", "today's"], heard.Order());

        void Hear(string topic, string who) => hub.Subscribe<DrawUpdatedEvent>(topic, _ =>
        {
            heard.Add(who);
            return Task.CompletedTask;
        });
    }
}
