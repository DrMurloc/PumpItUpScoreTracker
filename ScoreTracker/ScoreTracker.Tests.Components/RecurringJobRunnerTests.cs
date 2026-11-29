using MassTransit;
using Moq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecurringJobRunnerTests
{
    private static readonly MixEnum[] BoardMixes =
        { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    public async Task TheWeeklyRunRotatesEveryMixThatRunsABoard()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishUpdateWeeklyCharts();

        foreach (var mix in BoardMixes)
            bus.Verify(b => b.Publish(It.Is<RotateWeeklyChartsCommand>(c => c.Mix == mix),
                It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.IsAny<RotateWeeklyChartsCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(BoardMixes.Length));
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    public async Task TheDailyRunRotatesEveryMixThatRunsABoard()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishRotateDailyStep();

        foreach (var mix in BoardMixes)
            bus.Verify(b => b.Publish(It.Is<RotateDailyStepCommand>(c => c.Mix == mix),
                It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.IsAny<RotateDailyStepCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(BoardMixes.Length));
    }
}
