using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Controllers;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SitemapControllerTests
{
    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task TheTierListFoldersAreTheSinglesAndTheDoublesOfPhoenix2()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Make(MixEnum.Phoenix, ChartType.Single, 5), Make(MixEnum.Phoenix, ChartType.Double, 23) });
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Make(MixEnum.Phoenix2, ChartType.Double, 24), Make(MixEnum.Phoenix2, ChartType.CoOp, 2),
                Make(MixEnum.Phoenix2, ChartType.Single, 20), Make(MixEnum.Phoenix2, ChartType.Double, 9),
                Make(MixEnum.Phoenix2, ChartType.Single, 7), Make(MixEnum.Phoenix2, ChartType.Single, 20)
            });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object).GetSitemap(CancellationToken.None));

        Assert.Equal(new[]
        {
            "/TierLists", "/TierLists/Single/7", "/TierLists/Single/20", "/TierLists/Double/9", "/TierLists/Double/24"
        }, XDocument.Parse(result.Content!).Descendants()
            .Where(e => e.Name.LocalName == "loc" && e.Value.Contains("/TierLists"))
            .Select(e => new Uri(e.Value).AbsolutePath));
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task TheChartListComesOnceAfterItsChartPagesAndBeforeTheTierLists()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Make(MixEnum.Phoenix, ChartType.Single, 5) });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object).GetSitemap(CancellationToken.None));

        Assert.Equal(new[] { "/Welcome", "/Charts/phoenix/song-single-5/s5", "/Charts", "/TierLists" },
            XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc").Take(4)
                .Select(e => new Uri(e.Value).AbsolutePath));
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task TheLifeCalculatorComesLastAndTheOldPhoenixToXXCalculatorIsNotListed()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object).GetSitemap(CancellationToken.None));

        var pages = XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc")
            .Select(e => new Uri(e.Value).AbsolutePath).ToArray();
        Assert.Equal("/LifeCalculator", pages[^1]);
        Assert.DoesNotContain("/PhoenixToXXCalculator", pages);
    }

    private static Chart Make(MixEnum mix, ChartType type, int level)
    {
        return ChartSlugsTests.BuildChart(Guid.NewGuid(), $"Song {type} {level}", mix, level, type);
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task ThePairPlayersLookForFollowsTheTimelinesPairsOnce()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object).GetSitemap(CancellationToken.None));

        var pairs = XDocument.Parse(result.Content!).Descendants()
            .Where(e => e.Name.LocalName == "loc" && e.Value.Contains("/MixChanges/"))
            .Select(e => new Uri(e.Value).AbsolutePath)
            .ToArray();
        Assert.Equal(new[]
        {
            "/MixChanges/phoenix/rise-arcade", "/MixChanges/rise-arcade/rise", "/MixChanges/rise/phoenix-2",
            "/MixChanges/phoenix/phoenix-2"
        }, pairs.TakeLast(4));
        Assert.Equal(pairs.Length, pairs.Distinct().Count());
    }
}
