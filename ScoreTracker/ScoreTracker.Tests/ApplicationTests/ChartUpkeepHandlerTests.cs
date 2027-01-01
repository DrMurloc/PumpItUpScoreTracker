using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Domain.SecondaryPorts;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartUpkeepHandlerTests
{
    private readonly Mock<IChartRepository> _charts = new(MockBehavior.Strict);

    [Fact]
    [Trait("Verifies", "ADMIN-015")]
    [Trait("Verifies", "VIDEO-011")]
    public async Task AVideoIsSavedWithItsChannelBeforeTheChartsAreReadAgain()
    {
        var (chart, video, order) = (Guid.NewGuid(), new Uri("https://www.youtube.com/embed/aaaaaaaaaaa"), new MockSequence());
        _charts.InSequence(order).Setup(c => c.SetChartVideo(chart, video, "EXAMPLE CHANNEL", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _charts.InSequence(order).Setup(c => c.ClearCache());

        await new ChartUpkeepHandler(_charts.Object).Handle(new SetChartVideoCommand(chart, video, "EXAMPLE CHANNEL"), CancellationToken.None);

        _charts.Verify(c => c.ClearCache(), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-013")]
    public async Task ClearingForgetsWhatIsKeptOfTheCharts()
    {
        _charts.Setup(c => c.ClearCache());

        await new ChartUpkeepHandler(_charts.Object).Handle(new ClearChartCacheCommand(), CancellationToken.None);

        _charts.Verify(c => c.ClearCache(), Times.Once);
    }
}
