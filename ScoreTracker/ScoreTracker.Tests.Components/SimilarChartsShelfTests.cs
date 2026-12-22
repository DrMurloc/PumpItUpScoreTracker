using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor.Services;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SimilarChartsShelfTests : TestContext
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();

    public SimilarChartsShelfTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices(o => o.PopoverOptions.CheckForPopoverProvider = false);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), IsProvisionalFallback: false));
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_currentUser.Object);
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

    private static ChartSharedBadgeRecord Badge(string badge, double coverage)
    {
        return new ChartSharedBadgeRecord(badge, coverage);
    }

    private static string[] Chips(IRenderedFragment cut)
    {
        return cut.FindAll(".chart-card-why b").Select(e => e.TextContent.Trim()).ToArray();
    }

    private static ChartSimilarityRecord Edge(double score, params ChartSharedBadgeRecord[] badges)
    {
        return new ChartSimilarityRecord(Guid.NewGuid(), score, SkillScore: score, IntensityScore: score,
            SharedBadges: badges);
    }

    private void SetupEdges(Guid chartId, params ChartSimilarityRecord[] edges)
    {
        SetupEdges(chartId, edges, levels: null);
    }

    private void SetupEdges(Guid chartId, ChartSimilarityRecord[] edges, IReadOnlyDictionary<Guid, int>? levels)
    {
        _mediator.Setup(m => m.Send(It.Is<GetSimilarChartsQuery>(q => q.ChartId == chartId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(edges);
        var charts = new List<Chart> { ChartSlugsTests.BuildChart(chartId, song: "Anchor") };
        foreach (var edge in edges)
            charts.Add(ChartSlugsTests.BuildChart(edge.ChartId, song: $"Song {edge.ChartId:N}",
                level: levels != null && levels.TryGetValue(edge.ChartId, out var l) ? l : 21));
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<Guid, ChartStepAnalysisRecord>)
                new Dictionary<Guid, ChartStepAnalysisRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<ChartVideoInformation>)Array.Empty<ChartVideoInformation>());
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void ChipsNameTheBadgesThePairSharesAtTheirSharedCoverage()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5), Badge("anchor_run", 0.25)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("Brackets50%", Chips(cut));
        Assert.Contains("Anchor Runs25%", Chips(cut));
        Assert.DoesNotContain("same skill profile", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void ATraceOfABadgeIsNotAReason()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5), Badge("drill", 0.04)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("Brackets50%", Chips(cut));
        Assert.DoesNotContain("Drills", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void AtMostThreeChipsRender()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.9), Badge("anchor_run", 0.8),
            Badge("drill", 0.7), Badge("jack", 0.6)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("Brackets90%", Chips(cut));
        Assert.Contains("Anchor Runs80%", Chips(cut));
        Assert.Contains("Drills70%", Chips(cut));
        Assert.DoesNotContain("Jacks", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void AnUnmappedBadgeIsHumanizedRatherThanDumpedRaw()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("spin_move", 0.5), Badge("cross-pad_shuffle", 0.4)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("Spin Move50%", Chips(cut));
        Assert.Contains("Cross-pad Shuffle40%", Chips(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-004")]
    [Trait("Verifies", "SIMILAR-006")]
    public void EdgesUnderTheRenderFloorAreNotMatchesButAreStillOffered()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.30, Badge("bracket", 0.5)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("No significant matches", cut.Markup);
        Assert.Contains("Brackets50%", Chips(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-004")]
    [Trait("Verifies", "SIMILAR-006")]
    public void MatchesAndNearMissesAreSeparatedRatherThanBlended()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.80, Badge("bracket", 0.5)), Edge(0.30, Badge("twist_90", 0.4)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.DoesNotContain("No significant matches", cut.Markup);
        Assert.Contains("Brackets50%", Chips(cut));
        Assert.Contains("Didn't quite make the cut (1)", cut.Markup);
        Assert.Contains("Twist 9040%", Chips(cut));
    }


    private static IRenderedComponent<SimilarChartsShelf> OpenPanel(IRenderedComponent<SimilarChartsShelf> cut)
    {
        cut.Find(".chart-shelf-addfilter").Click();
        return cut;
    }

    private static void SwitchOn(IRenderedComponent<SimilarChartsShelf> cut, int dimension)
    {
        cut.FindAll(".chart-shelf-ftoggles input")[dimension].Change(true);
    }

    private const int Folder = 0;
    private const int ScoringLevel = 1;
    private const int Bpm = 2;
    private const int Nps = 3;

    [Fact]
    [Trait("Verifies", "SIMILAR-011")]
    public void NoFilterIsOnUntilOneIsSwitchedOn()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        Assert.All(cut.FindAll(".chart-shelf-ftoggles input"), i => Assert.False(i.HasAttribute("checked")));
        Assert.Empty(cut.FindAll(".range-slider"));
        Assert.Contains("Switch on a filter", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-011")]
    public void SwitchingOnAFilterOpensItOnTheAnchorsOwnNeighbourhood()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        SwitchOn(cut, Folder);

        Assert.Contains("D18 – D22", cut.Find(".range-slider-value").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-011")]
    public void TheCountIsWhatApplyWillActuallyCompare()
    {
        var anchor = Guid.NewGuid();
        var near = Edge(0.9, Badge("bracket", 0.5));
        var far = Edge(0.8, Badge("bracket", 0.4));
        SetupEdges(anchor, new[] { near, far }, new Dictionary<Guid, int> { [far.ChartId] = 25 });
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        SwitchOn(cut, Folder);

        Assert.Contains("Comparing 1 charts", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-011")]
    public void ADimensionTheAnchorHasNoValueForCannotBeSwitchedOn()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        var toggles = cut.FindAll(".chart-shelf-ftoggles input");
        Assert.False(toggles[Folder].HasAttribute("disabled"));
        Assert.False(toggles[ScoringLevel].HasAttribute("disabled"));
        Assert.True(toggles[Bpm].HasAttribute("disabled"));
        Assert.True(toggles[Nps].HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-011")]
    public void AnUnmeasuredChartFiltersAtItsListedLevel()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        SwitchOn(cut, ScoringLevel);

        Assert.Contains("18.0 – 22.0", cut.Find(".range-slider-value").TextContent);
        Assert.Contains("Comparing 1 charts", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-013")]
    public void ApplyNarrowsTheTargetListAndSaysWhatItSearched()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var filtered = Edge(0.7, Badge("bracket", 0.4));
        GetFilteredSimilarChartsQuery? sent = null;
        _mediator.Setup(m => m.Send(It.IsAny<GetFilteredSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback((object q, CancellationToken _) => sent = (GetFilteredSimilarChartsQuery)q)
            .ReturnsAsync(new FilteredSimilarChartsRecord(new[] { filtered }, ChartsCompared: 30));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));
        SwitchOn(cut, Folder);

        cut.Find(".chart-shelf-fgo").Click();

        Assert.Equal(18, sent!.MinLevel);
        Assert.Equal(22, sent.MaxLevel);
        Assert.Contains("Compared 30 charts", cut.Markup);
        Assert.Single(cut.FindAll(".chart-shelf-fchip"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-013")]
    public void ClearingAFilterGoesBackToThePrecalculatedGraph()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        _mediator.Setup(m => m.Send(It.IsAny<GetFilteredSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilteredSimilarChartsRecord(Array.Empty<ChartSimilarityRecord>(), ChartsCompared: 30));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));
        SwitchOn(cut, Folder);
        cut.Find(".chart-shelf-fgo").Click();
        Assert.Single(cut.FindAll(".chart-shelf-fchip"));

        cut.Find(".chart-shelf-fclear").Click();

        Assert.Empty(cut.FindAll(".chart-shelf-fchip"));
        Assert.Contains("Brackets50%", Chips(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public void TheOppositeIsShownRatherThanFiledUnderDidntQuiteMakeTheCut()
    {
        var anchor = Guid.NewGuid();
        var good = Edge(0.9, Badge("bracket", 0.5));
        var worst = Edge(0.02, Badge("bracket", 0.01));
        var alsoBad = Edge(0.05, Badge("bracket", 0.02));
        SetupEdges(anchor, new[] { good, worst, alsoBad }, levels: null);
        _mediator.Setup(m => m.Send(It.IsAny<GetLeastSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { worst, alsoBad });
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        cut.Find(".chart-shelf-fopposite input").Change(true);
        cut.Find(".chart-shelf-fgo").Click();

        Assert.Contains("the least like it", cut.Markup);
        Assert.Equal(2, cut.FindAll(".chart-shelf .chart-card-title h3").Count);
        Assert.Empty(cut.FindAll(".chart-shelf-nearmiss"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public void TheOppositeNeedsNoRangesAndSilencesTheOnesItCannotHonour()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));

        cut.Find(".chart-shelf-fopposite input").Change(true);

        Assert.All(cut.FindAll(".chart-shelf-ftoggles input"), i => Assert.True(i.HasAttribute("disabled")));
        Assert.False(cut.Find(".chart-shelf-fgo").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public void ClearingTheOppositeGoesBackToThePrecalculatedGraph()
    {
        var anchor = Guid.NewGuid();
        var good = Edge(0.9, Badge("bracket", 0.5));
        var worst = Edge(0.02, Badge("bracket", 0.01));
        SetupEdges(anchor, new[] { good, worst }, levels: null);
        _mediator.Setup(m => m.Send(It.IsAny<GetLeastSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { worst });
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));
        cut.Find(".chart-shelf-fopposite input").Change(true);
        cut.Find(".chart-shelf-fgo").Click();
        Assert.Contains("the least like it", cut.Markup);

        cut.Find(".chart-shelf-fclear").Click();

        Assert.DoesNotContain("the least like it", cut.Markup);
        Assert.Contains("Brackets50%", Chips(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-013")]
    public void AFilterThatFindsNothingStillSaysWhatItLookedThrough()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));
        _mediator.Setup(m => m.Send(It.IsAny<GetFilteredSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilteredSimilarChartsRecord(Array.Empty<ChartSimilarityRecord>(), ChartsCompared: 128));
        var cut = OpenPanel(RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor)));
        SwitchOn(cut, Folder);

        cut.Find(".chart-shelf-fgo").Click();

        Assert.Contains("Compared 128 charts", cut.Markup);
        Assert.Contains("none cleared the bar", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-006")]
    public void AnEmptyGraphExplainsItselfInsteadOfRenderingNothing()
    {
        var anchor = Guid.NewGuid();
        SetupEdges(anchor);

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Contains("Not enough data yet to name similar charts", cut.Markup);
    }

    private static string[] CardTitles(IRenderedFragment cut)
    {
        return cut.FindAll(".chart-shelf .chart-card-title h3").Select(e => e.TextContent.Trim()).ToArray();
    }

    private void SetupBlend(params (Guid ChartId, TierListCategory Category)[] entries)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(
                entries.Select(e => new SongTierListEntry("Pass", e.ChartId, e.Category, 0)).ToArray(),
                IsProvisionalFallback: false));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-010")]
    public void PersonalizingNeedsASignInButTheLensesNeverDo()
    {
        var anchor = Guid.NewGuid();
        _currentUser.SetupGet(u => u.IsLoggedIn).Returns(false);
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.All(cut.FindAll(".chart-shelf-sort button"), b => Assert.False(b.HasAttribute("disabled")));
        Assert.True(cut.Find(".chart-shelf-personal input").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-010")]
    public void SigningInUnlocksPersonalization()
    {
        var anchor = Guid.NewGuid();
        _currentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        SetupEdges(anchor, Edge(0.9, Badge("bracket", 0.5)));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.False(cut.Find(".chart-shelf-personal input").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-008")]
    public void NoSortingShowsTheMatchOrderItself()
    {
        var anchor = Guid.NewGuid();
        var best = Edge(0.90, Badge("bracket", 0.5));
        var worst = Edge(0.60, Badge("bracket", 0.5));
        SetupEdges(anchor, worst, best);

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));
        cut.FindAll(".chart-shelf-sort button")[0].Click();

        Assert.Equal(new[] { $"Song {worst.ChartId:N}", $"Song {best.ChartId:N}" }, CardTitles(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-008")]
    public void ScoreDifficultyOrdersByScoringLevelEasiestFirst()
    {
        var anchor = Guid.NewGuid();
        var harder = Edge(0.90, Badge("bracket", 0.5));
        var easier = Edge(0.60, Badge("bracket", 0.5));
        SetupEdges(anchor, harder, easier);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>
            {
                [anchor] = 21.0, [easier.ChartId] = 20.4, [harder.ChartId] = 22.6
            });

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));
        cut.FindAll(".chart-shelf-sort button")[2].Click();

        Assert.Equal(new[] { $"Song {easier.ChartId:N}", $"Song {harder.ChartId:N}" }, CardTitles(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-009")]
    public void PassDifficultyProjectsTheFolderRelativeTierOntoTheLevelScale()
    {
        var anchor = Guid.NewGuid();
        var hardD21 = Edge(0.90, Badge("bracket", 0.5));
        var easyD22 = Edge(0.60, Badge("bracket", 0.5));
        SetupEdges(anchor, new[] { hardD21, easyD22 }, new Dictionary<Guid, int>
        {
            [hardD21.ChartId] = 21, [easyD22.ChartId] = 22
        });
        SetupBlend((hardD21.ChartId, TierListCategory.Underrated), (easyD22.ChartId, TierListCategory.Overrated));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Equal(new[] { $"Song {hardD21.ChartId:N}", $"Song {easyD22.ChartId:N}" }, CardTitles(cut));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-008")]
    [Trait("Verifies", "SIMILAR-009")]
    public void AChartTheTierListCannotPlaceSortsLastRatherThanReadingAsEasy()
    {
        var anchor = Guid.NewGuid();
        var placed = Edge(0.60, Badge("bracket", 0.5));
        var unplaced = Edge(0.90, Badge("bracket", 0.5));
        SetupEdges(anchor, unplaced, placed);
        SetupBlend((placed.ChartId, TierListCategory.VeryHard));

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));

        Assert.Equal(new[] { $"Song {placed.ChartId:N}", $"Song {unplaced.ChartId:N}" }, CardTitles(cut));
    }

    private IRenderedComponent<SimilarChartCard> RenderCard(string? videoUrl = null,
        ChartIntensityFacts? anchorIntensity = null, ChartIntensityFacts? intensity = null,
        params ChartSharedBadgeRecord[] badges)
    {
        var record = Edge(0.8, badges);
        return RenderComponent<SimilarChartCard>(p => p
            .Add(c => c.Chart, ChartSlugsTests.BuildChart(record.ChartId, song: "Neighbour"))
            .Add(c => c.Record, record)
            .Add(c => c.VideoUrl, videoUrl)
            .Add(c => c.AnchorIntensity, anchorIntensity)
            .Add(c => c.Intensity, intensity));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void TheNameCarriesARealLinkSoCrawlersFollowIt()
    {
        var cut = RenderCard(badges: Badge("bracket", 0.5));

        var link = cut.Find(".chart-card-title a.chart-card-golink");
        Assert.StartsWith("/Charts/", link.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void TheNameIsItsOwnElementSoItCanTruncateAndKeepsItsTextInATooltip()
    {
        var cut = RenderCard(badges: Badge("bracket", 0.5));

        var name = cut.Find(".chart-card-title h3 > .chart-card-name");
        Assert.Equal("Neighbour", name.TextContent);
        Assert.Equal("Neighbour", name.GetAttribute("title"));
        Assert.Single(cut.FindAll(".chart-card-title h3 > .chart-card-name + a.chart-card-golink"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void ABpmThatChangesReadsAsItsLowestAndItsHighest()
    {
        var record = Edge(0.8, Badge("bracket", 0.5));
        var chart = ChartSlugsTests.BuildChart(record.ChartId, song: "Neighbour");
        chart = chart with { Song = chart.Song with { Bpm = SharedKernel.ValueTypes.Bpm.From(100, 440) } };

        var cut = RenderComponent<SimilarChartCard>(p => p.Add(c => c.Chart, chart).Add(c => c.Record, record));

        Assert.EndsWith("100 ~ 440 BPM", cut.Find(".chart-card-meta").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "VIDEO-003")]
    public void TheJacketPlaysAndTheLinkIsNowhereNearIt()
    {
        var cut = RenderCard(videoUrl: "https://example.invalid/v", badges: Badge("bracket", 0.5));

        Assert.Single(cut.FindAll("button.chart-card-art-playable"));
        Assert.Empty(cut.FindAll("button.chart-card-art a"));
        Assert.Empty(cut.FindAll("a .chart-card-art"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-001")]
    public void NoVideoMeansAnInertJacketRatherThanADeadButton()
    {
        var cut = RenderCard(badges: Badge("bracket", 0.5));

        Assert.Empty(cut.FindAll("button.chart-card-art"));
        Assert.Single(cut.FindAll("div.chart-card-art"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-003")]
    public void NothingLoadsUntilAsked()
    {
        var cut = RenderCard(videoUrl: "https://example.invalid/v", badges: Badge("bracket", 0.5));

        Assert.Empty(cut.FindAll("iframe"));

        cut.Find("button.chart-card-art-playable").Click();

        Assert.Equal("https://example.invalid/v?autoplay=1",
            cut.Find("iframe.chart-card-video").GetAttribute("src"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-003")]
    public void TheShelfHandsTheCardARealVideoUrl()
    {
        var anchor = Guid.NewGuid();
        var edge = Edge(0.9, Badge("bracket", 0.5));
        SetupEdges(anchor, edge);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<ChartVideoInformation>)new[]
            {
                new ChartVideoInformation(edge.ChartId, new Uri("https://example.invalid/watch"),
                    Name.From("Channel"))
            });

        var cut = RenderComponent<SimilarChartsShelf>(p => p.Add(s => s.ChartId, anchor));
        cut.Find("button.chart-card-art-playable").Click();

        Assert.Equal("https://example.invalid/watch?autoplay=1",
            cut.Find("iframe.chart-card-video").GetAttribute("src"));
    }

    [Fact]
    public void TheJacketAndTheBubbleAreSeparatelyAddressable()
    {
        var cut = RenderCard(badges: Badge("bracket", 0.5));

        Assert.Single(cut.FindAll(".chart-card-art > .chart-card-jacket"));
        Assert.Empty(cut.FindAll(".chart-card-jacket .chart-card-bubble"));
    }

    [Fact]
    public void TheBubbleLeavesWithTheJacketWhenTheVideoStarts()
    {
        var cut = RenderCard(videoUrl: "https://example.invalid/v", badges: Badge("bracket", 0.5));
        Assert.Single(cut.FindAll(".chart-card-bubble"));

        cut.Find("button.chart-card-art-playable").Click();

        Assert.Empty(cut.FindAll(".chart-card-bubble"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-003")]
    public void WatchingReplacesTheArtRatherThanGrowingTheCard()
    {
        var cut = RenderCard(videoUrl: "https://example.invalid/v", badges: Badge("bracket", 0.5));
        cut.Find("button.chart-card-art-playable").Click();

        Assert.Single(cut.FindAll(".chart-card-art-playing"));
        Assert.Contains("Brackets50%", Chips(cut));
        Assert.Single(cut.FindAll("a.chart-card-golink"));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void IntensityChipsNameAllThreeDimensionsWithBothSides()
    {
        var cut = RenderCard(
            anchorIntensity: new ChartIntensityFacts(10.7m, 0.217, 0.250),
            intensity: new ChartIntensityFacts(11.9m, 0.242, 0.148),
            badges: Badge("bracket", 0.5));

        var chips = cut.FindAll(".chart-card-why-intensity").Select(e => e.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "NPS10.7 → 11.9", "Sustain22% → 24%", "Bursts25% → 15%" }, chips);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void AnIntensityDimensionWithOnlyOneSideSaysNothing()
    {
        var cut = RenderCard(
            anchorIntensity: new ChartIntensityFacts(10.7m, 0.217, null),
            intensity: new ChartIntensityFacts(11.9m, null, 0.148),
            badges: Badge("bracket", 0.5));

        var chips = cut.FindAll(".chart-card-why-intensity").Select(e => e.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "NPS10.7 → 11.9" }, chips);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-007")]
    public void NoStepAnalysisMeansNoIntensityChips()
    {
        var cut = RenderCard(badges: Badge("bracket", 0.5));

        Assert.Empty(cut.FindAll(".chart-card-why-intensity"));
    }
}
