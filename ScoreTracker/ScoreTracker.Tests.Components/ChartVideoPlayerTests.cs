using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor.Services;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartVideoPlayerTests : TestContext
{
    private readonly Mock<IMediator> _mediator = new();

    public ChartVideoPlayerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices(o => o.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddSingleton(_mediator.Object);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        Services.AddScoped<ChartScoringLevels>();
        Services.AddHardmodeStub();
        var localizer = new Mock<IStringLocalizer<App>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));
        Services.AddSingleton(localizer.Object);
        this.RenderInteractive();
    }

    private Chart SetupChart(string? videoUrl)
    {
        var chart = ChartSlugsTests.BuildChart(song: "Anchor");
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Chart>)new[] { chart });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<ChartVideoInformation>)(videoUrl == null
                ? Array.Empty<ChartVideoInformation>()
                : new[] { new ChartVideoInformation(chart.Id, new Uri(videoUrl), Name.From("Some Channel")) }));
        return chart;
    }

    private IRenderedComponent<ChartVideoPlayer> Render(Chart chart) =>
        RenderComponent<ChartVideoPlayer>(p => p.Add(c => c.ChartId, chart.Id));

    [Fact]
    [Trait("Verifies", "VIDEO-002")]
    public void TheJacketItselfIsThePlayButton()
    {
        var cut = Render(SetupChart("https://www.youtube.com/embed/abc"));

        Assert.NotNull(cut.Find("button.chart-jacket-playable .chart-jacket-art"));
        Assert.NotNull(cut.Find("button.chart-jacket-playable .chart-jacket-play"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-002")]
    public async Task WatchingAutoplaysRatherThanLandingOnAPausedEmbed()
    {
        var cut = Render(SetupChart("https://www.youtube.com/embed/abc"));

        await cut.Find("button.chart-jacket-playable").ClickAsync(new MouseEventArgs());

        var src = cut.Find("iframe.chart-jacket-video").GetAttribute("src");
        Assert.Equal("https://www.youtube.com/embed/abc?autoplay=1", src);
        Assert.Contains("autoplay", cut.Find("iframe.chart-jacket-video").GetAttribute("allow")!);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-002")]
    public async Task TheVideoClosesBackToTheArt()
    {
        var cut = Render(SetupChart("https://www.youtube.com/embed/abc"));
        await cut.Find("button.chart-jacket-playable").ClickAsync(new MouseEventArgs());

        await cut.Find("button.chart-jacket-close").ClickAsync(new MouseEventArgs());

        Assert.Empty(cut.FindAll("iframe.chart-jacket-video"));
        Assert.NotNull(cut.Find("button.chart-jacket-playable"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-001")]
    public void NoVideoMeansAnInertJacketRatherThanADeadButton()
    {
        var cut = Render(SetupChart(null));

        Assert.Empty(cut.FindAll("button.chart-jacket-playable"));
        Assert.Empty(cut.FindAll(".chart-jacket-play"));
        Assert.NotNull(cut.Find(".chart-jacket-art"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-002")]
    public async Task TheBubbleLabelsTheArtAndVanishesWithIt()
    {
        var cut = Render(SetupChart("https://www.youtube.com/embed/abc"));
        Assert.NotNull(cut.Find(".chart-jacket-bubble"));

        await cut.Find("button.chart-jacket-playable").ClickAsync(new MouseEventArgs());

        Assert.Empty(cut.FindAll(".chart-jacket-bubble"));
    }
}
