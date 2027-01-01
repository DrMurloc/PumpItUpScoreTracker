using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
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
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix, null, null, null, true), It.IsAny<CancellationToken>()))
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
            await Sitemaps(mediator).GetSitemap(CancellationToken.None));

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
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix, null, null, null, true), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Make(MixEnum.Phoenix, ChartType.Single, 5) });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await Sitemaps(mediator).GetSitemap(CancellationToken.None));

        Assert.Equal(new[] { "/Welcome", "/Charts/phoenix/song-single-5/s5", "/Charts", "/TierLists" },
            XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc").Take(4)
                .Select(e => new Uri(e.Value).AbsolutePath));
    }

    [Theory]
    [Trait("Verifies", "SEO-014")]
    [Trait("Verifies", "TOGGLE-001")]
    [InlineData(FeatureState.Live, "/Welcome /Charts/phoenix/song-single-5/s5 /Songs/good-night /Songs/step-kara /Artists/banya /StepArtists/nimgo /Mixes/phoenix-2 /Mixes/phoenix-2/1.01.0 /Charts /Songs /Artists /StepArtists /Mixes /TierLists")]
    [InlineData(FeatureState.SemiDark, "/Welcome /Charts/phoenix/song-single-5/s5 /Charts /TierLists")]
    public async Task ThePagesOfSongsArtistsAndMixesComeAfterTheChartsAndTheirListsBesideTheChartListOnceTheyAreLive(FeatureState state, string first)
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix, null, null, null, true), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Make(MixEnum.Phoenix, ChartType.Single, 5) });
        mediator.Setup(m => m.Send(new GetSongAddressesQuery(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "/Songs/good-night", "/Songs/step-kara" });
        mediator.Setup(m => m.Send(new GetArtistAddressesQuery(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "/Artists/banya", "/StepArtists/nimgo" });
        mediator.Setup(m => m.Send(new GetMixAddressesQuery(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "/Mixes/phoenix-2", "/Mixes/phoenix-2/1.01.0" });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await Sitemaps(mediator, state).GetSitemap(CancellationToken.None));

        var pages = XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc").Select(e => new Uri(e.Value).AbsolutePath).ToArray();
        var expected = first.Split(' ');
        Assert.Equal(expected, pages.Take(expected.Length));
        Assert.Equal(state == FeatureState.Live, !pages.Any(page => page.StartsWith("/MixChanges", StringComparison.Ordinal)));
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
            await Sitemaps(mediator).GetSitemap(CancellationToken.None));

        var pages = XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc")
            .Select(e => new Uri(e.Value).AbsolutePath).ToArray();
        Assert.Equal("/LifeCalculator", pages[^1]);
        Assert.Contains("/MarchOfMurlocs/Rules", pages);
        Assert.DoesNotContain("/PhoenixToXXCalculator", pages);
    }

    [Fact]
    [Trait("Verifies", "SEO-015")]
    public async Task WhereTwoChartsShareAnAddressOnlyTheOneItOpensIsListed()
    {
        var charts = ChartSlugsTests.WithTheirHomes(
            On(MixEnum.Prime2, 2, "Pick Me", 16), On(MixEnum.Prime2, 1, "Pick Me", 16),
            On(MixEnum.Fiesta, 3, "Adios", 6), On(MixEnum.Fiesta, 4, "Adios", 6), On(MixEnum.Phoenix, 3, "Adios", 8),
            On(MixEnum.Phoenix, 6, "Twin", 9), On(MixEnum.Phoenix, 5, "Twin", 9), On(MixEnum.Fiesta, 6, "Twin", 4),
            On(MixEnum.Nx, 7, "Shadow", 5) with { IsGhost = true }, On(MixEnum.Nx, 8, "Shadow", 5),
            On(MixEnum.Nx, 9, "Alone", 5));
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IEnumerable<Chart>> request, CancellationToken _) =>
            {
                var query = (GetChartsQuery)request;
                return charts.Where(c => c.Mix == query.Mix && (query.IncludeGhosts || !c.IsGhost)).ToArray();
            });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await Sitemaps(mediator).GetSitemap(CancellationToken.None));

        var listed = XDocument.Parse(result.Content!).Descendants().Where(e => e.Name.LocalName == "loc")
            .Select(e => new Uri(e.Value).AbsolutePath).Where(p => p.StartsWith("/Charts/")).ToArray();
        Assert.Equal(new[]
        {
            "/Charts/fiesta/adios/s6", "/Charts/nx-new-xenesis/alone/s5", "/Charts/phoenix/adios/s8", "/Charts/phoenix/twin/s9",
            "/Charts/prime-2/pick-me/s16"
        }, listed.OrderBy(p => p, StringComparer.Ordinal));
        var addresses = new ChartUrlResolver(mediator.Object);
        foreach (var path in listed)
        {
            var parts = path.Split('/');
            var opened = await addresses.ResolveHistorical(parts[2], parts[3], parts[4], CancellationToken.None);
            Assert.Equal(path, opened!.CanonicalPath);
        }
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task TheSitemapIsMadeOnceForEverybodyWhoAsks()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Make(MixEnum.Phoenix, ChartType.Single, 5) });
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());
        using var cache = new MemoryCache(new MemoryCacheOptions());

        var first = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object, cache, new FakeFeatureToggles()).GetSitemap(CancellationToken.None));
        mediator.Invocations.Clear();
        var second = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object, cache, new FakeFeatureToggles()).GetSitemap(CancellationToken.None));

        Assert.Empty(mediator.Invocations);
        Assert.Contains("/Charts/phoenix/song-single-5/s5", second.Content);
        Assert.Equal((first.Content, "application/xml; charset=utf-8", null),
            (second.Content, second.ContentType, second.StatusCode));
    }

    private static SitemapController Sitemaps(Mock<IMediator> mediator, FeatureState everyMix = FeatureState.Dark)
    {
        var toggles = new FakeFeatureToggles();
        toggles.Set(FeatureToggle.EveryMix, everyMix);
        return new SitemapController(mediator.Object, new MemoryCache(new MemoryCacheOptions()), toggles);
    }

    private static Chart On(MixEnum mix, int id, string song, int level)
    {
        var debut = id is 3 or 6 ? MixEnum.Fiesta : mix;
        return ChartSlugsTests.BuildChart(new Guid(id, 0, 0, new byte[8]), song, mix, level, ChartType.Single)
            with { OriginalMix = debut };
    }

    private static Chart Make(MixEnum mix, ChartType type, int level)
    {
        return ChartSlugsTests.BuildChart(Guid.NewGuid(), $"Song {type} {level}", mix, level, type);
    }

    [Fact]
    public async Task ThePairPlayersLookForFollowsTheTimelinesPairsOnce()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await Sitemaps(mediator).GetSitemap(CancellationToken.None));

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
