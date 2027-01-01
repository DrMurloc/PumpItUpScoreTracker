using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartComments;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartDetailsPageTests : ComponentTestBase
{
    public ChartDetailsPageTests()
    {
        Services.AddSingleton<IMemoryCache>(new MemoryCache(new MemoryCacheOptions()));
        Services.AddScoped<ChartUrlResolver>();
        ComponentFactories.AddStub<ChartVideoPlayer>();
        ComponentFactories.AddStub<ChartRecordPanel>();
        ComponentFactories.AddStub<ChartEvidenceSection>();
        ComponentFactories.AddStub<StepChartCommentPanelOfToday>();
        ComponentFactories.AddStub<ChartLeaderboardScopes>();
        ComponentFactories.AddStub<SimilarChartsStaticGrid>();
        ComponentFactories.AddStub<SimilarChartsShelf>();
        SetRendererInfo(new RendererInfo("Static", false));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
    }

    private static Song PopTheTrack { get; } = new("Pop The Track", SongType.Arcade, new Uri("https://example.invalid/x.png"), TimeSpan.FromMinutes(2), "J-Mi & Midi-D Ft. Hanna Stockzell", Bpm.From(160));

    private IRenderedComponent<ChartDetails> Open(MixEnum mix, ChartType type, int level, LegacySlot? slot = null, MixEnum? inView = null, string? song = null) =>
        Open(new Chart(Guid.NewGuid(), mix, song == null ? PopTheTrack : PopTheTrack with { Name = song }, type, level, mix, null, 924, slot), inView);

    private IRenderedComponent<ChartDetails> Open(Chart chart, MixEnum? inView = null, params Chart[] besides)
    {
        var (mix, level) = (chart.Mix, chart.Level);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(inView ?? mix);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(besides.Append(chart).ToArray());
        Mediator.Setup(m => m.Send(new GetChartsBySongQuery(mix, chart.Song.Name), It.IsAny<CancellationToken>()))
            .ReturnsAsync(besides.Append(chart).ToArray());
        Mediator.Setup(m => m.Send(new GetChartVerdictQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartVerdictFacet[]
            {
                new HistoryVerdict(MixEnum.XX, new[] { new MixLevelRecord(MixEnum.XX, level), new MixLevelRecord(mix, level) }),
                new PopulationVerdict(147, 0.94)
            });
        Mediator.Setup(m => m.Send(new GetChartStepChartQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepChartRecord("test", DateTimeOffset.UnixEpoch, 10, true, default, 924, 924,
                Array.Empty<StepChartRowRecord>(), Array.Empty<StepChartHoldRecord>(), Array.Empty<decimal>(),
                Array.Empty<StepChartSegmentRecord>(), Array.Empty<StepChartRangeRecord>()));

        return RenderComponent<ChartDetails>(p => p
            .Add(c => c.MixSlug, ChartSlugs.MixSlug(mix))
            .Add(c => c.SongSlug, ChartSlugs.SlugifySong(chart.Song.Name))
            .Add(c => c.DifficultySlug, ChartSlugs.DifficultySlug(chart)));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, ChartType.Double, 20, null, "Pop The Track D20")]
    [InlineData(MixEnum.Phoenix, ChartType.CoOp, 3, null, "Pop The Track CoOp3")]
    [InlineData(MixEnum.Premiere2, ChartType.Single, 6, LegacySlot.Crazy, "Pop The Track Crazy 6")]
    [Trait("Verifies", "CPAGE-009")]
    public void TheHeadingNamesTheSongAndTheChartsDifficulty(MixEnum mix, ChartType type, int level, LegacySlot? slot,
        string heading)
    {
        var cut = Open(mix, type, level, slot);

        var title = Assert.Single(cut.FindAll("h1"));
        Assert.Equal(heading, title.TextContent);
        Assert.Equal("chart-hero-title", title.ClassName);
    }

    [Theory]
    [Trait("Verifies", "CPAGE-009")]
    [Trait("Verifies", "TOGGLE-003")]
    [InlineData(FeatureState.Live, true, "/Songs/pop-the-track")]
    [InlineData(FeatureState.Live, false, null)]
    [InlineData(FeatureState.SemiDark, true, null)]
    public void TheSongsNameInTheHeadingLeadsToTheSongsPageWhereItHasOne(FeatureState state, bool hasAPage, string? leadsTo)
    {
        Toggles.Set(FeatureToggle.EveryMix, state);
        Mediator.Setup(m => m.Send(It.IsAny<GetSongOfAChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(hasAPage ? new SongOfAChart(PopTheTrack, 9) : null);

        var title = Open(MixEnum.Phoenix, ChartType.Double, 20).Find("h1");

        Assert.Equal(("Pop The Track D20", leadsTo), (title.TextContent, title.QuerySelector("a")?.GetAttribute("href")));
        Mediator.Verify(m => m.Send(It.IsAny<GetSongOfAChartQuery>(), It.IsAny<CancellationToken>()), state == FeatureState.Live ? Times.Once : Times.Never);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-008")]
    [Trait("Verifies", "CPAGE-009")]
    [Trait("Verifies", "TOGGLE-003")]
    [InlineData(FeatureState.Live, "/Artists/max /StepArtists/exc")]
    [InlineData(FeatureState.SemiDark, "")]
    public void EachPersonInItsCreditsLeadsToTheirPageWhereTheyHaveOne(FeatureState state, string leadTo)
    {
        Toggles.Set(FeatureToggle.EveryMix, state);
        Mediator.Setup(m => m.Send(It.IsAny<GetSongOfAChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new SongOfAChart(PopTheTrack, 9)
        {
            Credit = [new CreditPiece("SLAM", "MAX", "/Artists/max"), new CreditPiece(" & "), new CreditPiece("Nato", "Nato")],
            StepsCredit = SongPages.By("EXC", "/StepArtists")
        });

        var page = Open(new Chart(Guid.NewGuid(), MixEnum.Phoenix, PopTheTrack, ChartType.Double, 20, MixEnum.Phoenix, "EXC", 924));

        Assert.Equal(leadTo, string.Join(' ', page.FindAll("a[href*='Artists/']").Select(person => person.GetAttribute("href"))));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-007")]
    public void EverySectionHasASecondLevelHeadingInTheLookOfAFifthOne()
    {
        var cut = Open(MixEnum.Phoenix, ChartType.Double, 20);

        var headings = cut.FindAll(".chart-section-head :is(h1, h2, h3, h4, h5, h6)");
        Assert.Equal(new[]
            {
                ("H2", "Chart Stats"), ("H2", "Step chart"), ("H2", "History"), ("H2", "Leaderboard"), ("H2", "Charts like this")
            },
            headings.Select(h => (h.TagName, h.TextContent)));
        Assert.All(headings, h => Assert.Contains("mud-typography-h5", h.ClassList));
    }

    [Theory]
    [Trait("Verifies", "GHOST-003")]
    [Trait("Verifies", "CPAGE-009")]
    [InlineData("S20", "S12 D24", "s12 [S20] d24")]
    [InlineData("S20", "D24 HD18-ghost HD21-ghost", "[S20] d24")]
    [InlineData("HD21-ghost", "S20 D24 HD18-ghost", "hd18 [HD21]")]
    [InlineData("S19-ghost", "S18 S20", "")]
    public void TheHeroLinksTheSongsOtherChartsOfItsOwnKindInTheirOrder(string shown, string besides, string bubbles)
    {
        var cut = Open(Drawn(shown), besides: besides.Split(' ').Select(Drawn).ToArray());

        Assert.Equal($"Pop The Track {shown.Replace("-ghost", "")}", cut.Find("h1").TextContent);
        Assert.Equal(bubbles, string.Join(' ', cut.FindAll(".chart-hero-siblings > *").Select(each => each.GetAttribute("href")?.Replace("/Charts/phoenix-2/pop-the-track/", "") ?? $"[{shown.Replace("-ghost", "")}]")));

        static Chart Drawn(string chart)
        {
            var name = chart.Replace("-ghost", "");
            var type = name.StartsWith("HD") ? ChartType.HalfDouble : name[0] == 'S' ? ChartType.Single : ChartType.Double;
            return new Chart(Guid.NewGuid(), MixEnum.Phoenix2, PopTheTrack, type, int.Parse(name.TrimStart('H', 'D', 'S')), MixEnum.Phoenix2, null, 924, IsGhost: name != chart);
        }
    }

    [Theory]
    [Trait("Verifies", "CHANNEL-013")]
    [InlineData(Channel.KPop, "Channel: K-Pop")]
    [InlineData(null, null)]
    public void TheChannelTileNamesTheSongsChannelAndIsGoneWithoutOne(Channel? channel, string? says)
    {
        var cut = Open(new Chart(Guid.NewGuid(), MixEnum.Phoenix, PopTheTrack with { Channel = channel }, ChartType.Double, 21, MixEnum.Phoenix, null, 924));

        Assert.Equal(says, cut.FindAll(".chart-hero-facts > div").SingleOrDefault(tile => tile.QuerySelector(".chart-fact-label")!.TextContent == "Channel")?.QuerySelector(".chart-fact-value")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-006")]
    public void AnOldMixsSongWithAnOddNameAndTwentySevenPlayersHasItsPage()
    {
        var cut = Open(MixEnum.Infinity, ChartType.CoOp, 27, inView: MixEnum.Phoenix2, song: "Gargoyle - FULL SONG -");

        Assert.Equal("Gargoyle - FULL SONG - CoOp27", cut.Find("h1").TextContent);
        Assert.Equal(MixEnum.Infinity, cut.FindComponent<Stub<ChartEvidenceSection>>().Instance.Parameters.Get(p => p.Mix));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-006")]
    public void AChartTheMixInViewDoesNotHoldIsReadOnItsOwnMixInEverySection()
    {
        var cut = Open(MixEnum.XX, ChartType.Double, 20, inView: MixEnum.Phoenix2);

        Assert.Equal(new[] { "Chart Stats", "Step chart", "History", "Leaderboard", "Charts like this" },
            cut.FindAll(".chart-section-head h2").Select(h => h.TextContent));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartRecordPanel>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartEvidenceSection>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<ChartLeaderboardScopes>>().Instance.Parameters.Get(p => p.Mix));
        Assert.Equal(MixEnum.XX, cut.FindComponent<Stub<SimilarChartsShelf>>().Instance.Parameters.Get(p => p.Mix));
    }

    [Fact]
    [Trait("Verifies", "CPAGE-010")]
    public void TheBpmTileReadsTheSongsBpm()
    {
        var cut = Open(MixEnum.Phoenix, ChartType.Double, 20);

        Assert.Equal("160", cut.Find(".chart-fact-value").TextContent);
    }
}
