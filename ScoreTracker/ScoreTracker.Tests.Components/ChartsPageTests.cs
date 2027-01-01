using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartsPageTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();
    private SearchChartsQuery? _lastQuery;

    public ChartsPageTests()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>()))
            .ReturnsAsync(MixEnum.Phoenix);
        _uiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string?)null);
        Services.AddSingleton(_uiSettings.Object);

        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.ChartIntelligence.Contracts.Queries.GetChartScoringLevelsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(
                new[] { MakeResult("District 1", 21), MakeResult("Bee", 23) }, 2));
        _mediator.Setup(m => m.Send(It.IsAny<GetMixVersionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MixVersionRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SavedChartRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchBadgesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartBadge>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchArtistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSearchVocabularyEntry>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchStepArtistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSearchVocabularyEntry>());
        _mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.OfficialMirror.Contracts.Queries.GetOfficialPopularityQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreTracker.OfficialMirror.Contracts.OfficialPopularityRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartBadgeChipsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartBadgeChipRecord>>());
        _mediator.Setup(m => m.Send(
                It.IsAny<ScoreTracker.ChartIntelligence.Contracts.Queries.GetTierListWithFallbackQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreTracker.ChartIntelligence.Contracts.TierListResult(
                Array.Empty<SongTierListEntry>(), false));
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(Mock.Of<IAdminNotificationClient>());
        Services.AddScoped<ChartScoringLevels>();
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>());
        Services.AddLogging();

        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
    }

    private void SignIn()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/avatar.png"), null));
    }

    internal static ChartSearchResult MakeResult(string song, int level,
        MixEnum mix = MixEnum.Phoenix, ChartSearchMyState? my = null,
        IReadOnlyList<ChartBadge>? badges = null, TierListCategory? communityVote = null,
        TierListCategory? passDifficulty = null, Bpm? bpm = null)
    {
        var chart = new Chart(Guid.NewGuid(), mix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromSeconds(125), "BanYa", bpm ?? Bpm.From(160, 160)),
            ChartType.Double, level, mix, "SUNNY", 700);
        return new ChartSearchResult(chart, mix,
            badges ?? Array.Empty<ChartBadge>(), 11.2m,
            passDifficulty, null, communityVote, 21.4, null, 40, 2, my);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, false)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.XX, false)]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "CHARTS-013")]
    public void ThePageOpensOnTheSearchThePlainListShows(MixEnum mix, bool signedIn)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        if (signedIn) SignIn();

        RenderComponent<Charts>().WaitForAssertion(() => Assert.NotNull(_lastQuery));

        Assert.Equal(new SearchChartsQuery { Mix = mix },
            _lastQuery! with { UserId = null, IncludeFacetCounts = false, IncludeScoreCounts = false });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-025")]
    public async Task ThePageSaysItHasOpenedWithItsFirstResultsAndTakesThatBackForNoLaterSearch()
    {
        var first = HoldTheSearch();
        var cut = RenderComponent<Charts>();

        Assert.Single(cut.FindAll(".mud-progress-circular"));
        Assert.Empty(cut.FindAll("[data-island-ready]"));

        first.SetResult(new ChartSearchResultPage(new[] { MakeResult("District 1", 21), MakeResult("Bee", 23) }, 2));
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, cut.FindAll(".srp-card").Count);
            Assert.Single(cut.FindAll("[data-island-ready]"));
        });
        Assert.Equal("Song List and Charts — Phoenix | PIU Scores",
            Render(cut.FindComponent<PageTitle>().Instance.ChildContent!).Markup);

        var second = HoldTheSearch();
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        var changing = cut.FindAll(".srp-drawer input")[0].ChangeAsync(new ChangeEventArgs { Value = "bee" });
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".mud-progress-circular")));
        Assert.Single(cut.FindAll("[data-island-ready]"));

        second.SetResult(new ChartSearchResultPage(new[] { MakeResult("Bee", 23) }, 1));
        await changing;
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-002")]
    public async Task BackAndForwardShowTheSearchOfTheAddressInOneSearchAndAddNoStep()
    {
        AnswerWithThePageNumber();
        var cut = RenderComponent<Charts>();
        await PressPage(cut, 2);
        await PressPage(cut, 3);
        ShowsPage(cut, 3);
        var steps = Steps();
        var searches = Searches();

        Step("/Charts?Page=2");
        ShowsPage(cut, 2);
        Step("/Charts");
        ShowsPage(cut, 1);
        Step("/Charts?Page=2");
        ShowsPage(cut, 2);
        Assert.Equal(steps, Steps());
        Assert.Equal(searches + 3, Searches());

        await PressPage(cut, 4);
        ShowsPage(cut, 4);
        Step("/Charts?Page=2");
        ShowsPage(cut, 2);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-002")]
    [Trait("Verifies", "CHARTS-004")]
    public async Task AStepSetsTheFiltersTheSortTheChipsAndTheDrawer()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());

        Step("/Charts?Song=bee&LevelMin=20&LevelMax=22&Type=Double&SongType=Remix&Sort=Name&Dir=desc");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(("bee", 20, 22, ChartSearchSort.Name, true), (_lastQuery!.SongNameContains, _lastQuery.LevelMin,
                _lastQuery.LevelMax, _lastQuery.Sort, _lastQuery.SortDescending));
            Assert.Equal(new[] { "⇅ Name ↓", "Song Name: “bee”", "Level 20–22", "Double", "Remix" }, Chips(cut));
            Assert.Equal("bee", cut.FindAll(".srp-drawer input")[0].GetAttribute("value"));
            Assert.Equal(new[] { "Double", "Remix" },
                cut.FindAll(".srp-facet-chip-on").Select(c => c.TextContent.Trim()));
        });

        Step("/Charts");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(new SearchChartsQuery { Mix = MixEnum.Phoenix },
                _lastQuery! with { UserId = null, IncludeFacetCounts = false, IncludeScoreCounts = false });
            Assert.Empty(Chips(cut));
            Assert.Equal(string.Empty, cut.FindAll(".srp-drawer input")[0].GetAttribute("value") ?? string.Empty);
            Assert.Empty(cut.FindAll(".srp-facet-chip-on"));
        });
    }

    [Theory]
    [Trait("Verifies", "CHARTS-003")]
    [InlineData("Difficulty=20&ChartType=Double", "Level 20|Double")]
    [InlineData("SongName=wire&SongArtist=BanYa", "Song Name: “wire”|BanYa")]
    [InlineData("ScoreState=passed", "Passed")]
    [InlineData("ScoreState=broken", "Failed")]
    [InlineData("ScoreState=notpassed", "Failed")]
    [InlineData("ScoreState=ungraded", "Unplayed")]
    [InlineData("Difficulty=20&ChartType=Double&SongName=wire&LevelMin=22&LevelMax=23&Type=Single&Song=bee", "Song Name: “bee”|Level 22–23|Single")]
    public void TheOldPagesNamesAreReadWhereTheNewOneIsAbsent(string asked, string chips)
    {
        SignIn();
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo($"/Charts?{asked}");

        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(chips, string.Join('|', Chips(cut))));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-002")]
    public async Task QuickStepsBackEndOnTheLastAddressWhenAnEarlierSearchComesInLate()
    {
        AnswerWithThePageNumber();
        var cut = RenderComponent<Charts>();
        await PressPage(cut, 2);
        var late = new TaskCompletionSource<ChartSearchResultPage>();
        _mediator.Setup(m => m.Send(It.Is<SearchChartsQuery>(q => q.Page == 3), It.IsAny<CancellationToken>()))
            .Returns(late.Task);
        var pressing = PressPage(cut, 3);

        Step("/Charts?Page=2");
        Step("/Charts");
        ShowsPage(cut, 1);
        late.SetResult(new ChartSearchResultPage(new[] { MakeResult("Page 3", 20) }, 96));
        await pressing;

        ShowsPage(cut, 1);
    }

    private void AnswerWithThePageNumber()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<ChartSearchResultPage> q, CancellationToken _) =>
                new ChartSearchResultPage(new[] { MakeResult($"Page {((SearchChartsQuery)q).Page}", 20) }, 96));
    }

    private static Task PressPage(IRenderedComponent<Charts> cut, int page)
    {
        return cut.InvokeAsync(() => cut.FindComponent<MudPagination>().Instance.SelectedChanged.InvokeAsync(page));
    }

    private static void ShowsPage(IRenderedComponent<Charts> cut, int page)
    {
        cut.WaitForAssertion(() =>
        {
            Assert.Contains($"Page {page}", Assert.Single(cut.FindAll(".srp-card")).TextContent);
            Assert.Equal(page, cut.FindComponent<MudPagination>().Instance.Selected);
            Assert.Empty(cut.FindAll(".srp-count .mud-progress-circular"));
        });
    }

    private static string[] Chips(IRenderedComponent<Charts> cut)
    {
        return cut.FindAll(".srp-chip").Select(c => c.TextContent.Trim()).ToArray();
    }

    private void Step(string address)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
    }

    private int Steps()
    {
        return JSInterop.Invocations["history.pushState"].Count;
    }

    private int Searches()
    {
        return _mediator.Invocations.Count(i => i.Arguments[0] is SearchChartsQuery);
    }

    private TaskCompletionSource<ChartSearchResultPage> HoldTheSearch()
    {
        var held = new TaskCompletionSource<ChartSearchResultPage>();
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>())).Returns(held.Task);
        return held;
    }

    [Fact]
    [Trait("Verifies", "CHARTS-001")]
    public void TheStackRendersCountAndCards()
    {
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("2 charts", cut.Markup);
            Assert.Equal(2, cut.FindAll(".srp-card").Count);
        });
        Assert.DoesNotContain("srp-search", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-019")]
    public void CardsKeepTheirHrefSoANewTabStillReachesTheChartPage()
    {
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() =>
        {
            var links = cut.FindAll(".srp-card-link");
            Assert.Equal(2, links.Count);
            Assert.All(links, l => Assert.StartsWith("/Charts/phoenix/", l.GetAttribute("href")));
        });
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    [Trait("Verifies", "CHARTS-019")]
    public void ClickingACardOpensTheDetailsDialogInsteadOfNavigating()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        var startedAt = Services.GetRequiredService<NavigationManager>().Uri;

        cut.Find(".srp-card-link").Click();

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.FindComponent<ChartDetailsDialog>();
            Assert.True(dialog.Instance.Visible);
            Assert.Equal("District 1", dialog.Instance.Chart!.Song.Name.ToString());
        });
        Assert.Equal(startedAt, Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-002")]
    [Trait("Verifies", "CHARTS-004")]
    public void ASongNameFilterBecomesAChipCountsOnTheFunnelAndRequeries()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));

        cut.Find("button[aria-label=Filters]").Click();
        var songInput = cut.FindAll(".srp-drawer input")[0];
        songInput.Change("bee");

        cut.WaitForAssertion(() =>
        {
            Assert.NotNull(_lastQuery);
            Assert.Equal("bee", _lastQuery!.SongNameContains);
            Assert.Contains("Song Name", cut.Find(".srp-chip-row").TextContent);
        });
        JSInterop.VerifyInvoke("history.pushState");
    }

    [Fact]
    [Trait("Verifies", "CHARTS-005")]
    public void TheFilterDrawerClosesFromItsFootAsWellAsItsHead()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();
        cut.WaitForAssertion(() => Assert.Contains("mud-drawer--open", DrawerClasses(cut)));

        cut.Find(".srp-drawer-foot button").Click();

        cut.WaitForAssertion(() => Assert.Contains("mud-drawer--closed", DrawerClasses(cut)));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-004")]
    public void ClearAllReturnsToTheBareQuery()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();
        cut.FindAll(".srp-drawer input")[0].Change("bee");
        cut.WaitForAssertion(() => Assert.Equal("bee", _lastQuery!.SongNameContains));
        ChipNamed(cut, "Double").Click();
        cut.WaitForAssertion(() => Assert.Contains(ChartType.Double, _lastQuery!.Types!));

        var clearAll = cut.FindAll("button").Single(b => b.TextContent.Trim() == "Clear all");
        clearAll.Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Null(_lastQuery!.SongNameContains);
            Assert.Null(_lastQuery.Types);
        });
    }

    private static AngleSharp.Dom.IElement ChipNamed(IRenderedComponent<Charts> cut, string label)
    {
        return cut.FindAll(".srp-facet-chip").First(c => c.TextContent.Trim().StartsWith(label));
    }

    private const string EveryFilterKey =
        "songType,channel,artist,stepArtist,bpm,nps,noteCount,duration,skills,debutMix,version,legacySlot," +
        "passDifficulty,scoreDifficulty,communityVote,passRate,scoringLevel,lists," +
        "phoenixGrade,phoenixPlate,phoenixScore,legacyGrade,recorded";

    private void ShowEveryFilter()
    {
        _uiSettings.Setup(u => u.GetSetting("Charts__ShownFilters", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(EveryFilterKey);
    }

    private static string DrawerClasses(IRenderedComponent<Charts> cut)
    {
        return cut.Find(".mud-drawer").GetAttribute("class") ?? string.Empty;
    }

    private static void OpenMoreFilters(IRenderedComponent<Charts> cut)
    {
    }

    [Fact]
    [Trait("Verifies", "CHARTS-007")]
    public void ChartTypeChipsSpellTypesOutCarryCountsAndHideWhatTheMixLacks()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[] { MakeResult("District 1", 21) }, 1,
                new ChartSearchFacetCounts(
                    new Dictionary<ChartType, int> { [ChartType.Double] = 812, [ChartType.Single] = 799 },
                    new Dictionary<SongType, int>(), new Dictionary<string, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<LegacySlot, int>(),
                    new Dictionary<MixEnum, int>(), new Dictionary<ChartScoreStateFilter, int>(),
                    new Dictionary<int, int>())));
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));

        cut.Find("button[aria-label=Filters]").Click();

        Assert.Contains("Double (812)", cut.Markup);
        Assert.Contains("Single (799)", cut.Markup);
        Assert.DoesNotContain(">S<", cut.Markup);
        Assert.DoesNotContain("Single Performance", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-005")]
    public void ScoreStateChipsAreMultiSelect()
    {
        SignIn();
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();

        ChipNamed(cut, "Unplayed").Click();
        cut.WaitForAssertion(() => Assert.Equal(new[] { ChartScoreStateFilter.Unplayed }, _lastQuery!.ScoreStates!));
        ChipNamed(cut, "Failed").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, _lastQuery!.ScoreStates!.Count);
            Assert.Contains(ChartScoreStateFilter.Failed, _lastQuery.ScoreStates);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-005")]
    public void TheDrawerOpensOnTheBasicsUntilTheLongTailIsPicked()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();

        Assert.Empty(cut.FindAll(".srp-badge-cloud"));
        Assert.DoesNotContain("Community intelligence", cut.Markup);
        Assert.NotEmpty(cut.FindAll(".srp-more-filters"));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-006")]
    public void APickedFilterRendersAndTheChoiceIsRemembered()
    {
        ShowEveryFilter();

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Community intelligence", cut.Markup);
            Assert.Contains("Short Cut", cut.Markup);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-006")]
    public void DroppingAFilterFromThePickListClearsWhatItWasFiltering()
    {
        ShowEveryFilter();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?SongType=Remix");
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(new[] { SongType.Remix }, _lastQuery!.SongTypes));

        cut.Find("button[aria-label=Filters]").Click();
        var pickList = cut.FindComponents<MudSelect<string>>()
            .First(s => s.Instance.Class?.Contains("srp-more-filters") == true);
        var kept = EveryFilterKey.Split(',').Where(k => k != "songType").ToArray();
        cut.InvokeAsync(() => pickList.Instance.SelectedValuesChanged.InvokeAsync(kept));

        cut.WaitForAssertion(() =>
        {
            Assert.Empty(_lastQuery!.SongTypes ?? Array.Empty<SongType>());
            Assert.DoesNotContain("Short Cut", cut.Markup);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-006")]
    public void AFilterArrivingByUrlShowsItselfWithoutBeingPicked()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?SongType=Remix");
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();

        cut.WaitForAssertion(() => Assert.Contains("Short Cut", cut.Markup));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-012")]
    public void EveryRangeFacetOffersTwoDraggableThumbsThatFilter()
    {
        ShowEveryFilter();
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchRangesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchRanges(84, 300, 2m, 22m, 120, 3200, 45, 320, 17.0, 27.5));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();
        OpenMoreFilters(cut);

        cut.WaitForAssertion(() =>
            Assert.True(cut.FindAll(".range-slider input[type=range]").Count >= 16));

        var bpm = cut.FindAll(".range-slider").First(s => s.TextContent.StartsWith("BPM"));
        bpm.QuerySelectorAll("input[type=range]")[0].Change("150");

        cut.WaitForAssertion(() => Assert.Equal(150, _lastQuery!.BpmMin));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-011")]
    public void AnonymousVisitorsGetNoScoreStateFilterOrMyOverlay()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));

        cut.Find("button[aria-label=Filters]").Click();

        Assert.DoesNotContain("Score State", cut.Markup);
        Assert.Empty(cut.FindAll(".srp-card-my"));
        Assert.Null(_lastQuery!.UserId);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-011")]
    public void SignedInVisitorsSearchAsThemselves()
    {
        SignIn();

        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() =>
        {
            Assert.NotNull(_lastQuery?.UserId);
            Assert.NotEmpty(cut.FindAll(".srp-card-my"));
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-009")]
    public void TheBadgeCloudTogglesGranularBadgesWithResultCounts()
    {
        ShowEveryFilter();
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchBadgesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartBadge("staggered_bracket", "Staggered Brackets", BadgeCategory.Brackets)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchArtistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSearchVocabularyEntry>());
        _mediator.Setup(m => m.Send(It.IsAny<GetSearchStepArtistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartSearchVocabularyEntry>());
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[] { MakeResult("District 1", 21) }, 1,
                new ChartSearchFacetCounts(
                    new Dictionary<ChartType, int>(),
                    new Dictionary<SongType, int>(),
                    new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["staggered_bracket"] = 7 },
                    new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<LegacySlot, int>(),
                    new Dictionary<MixEnum, int>(), new Dictionary<ChartScoreStateFilter, int>(),
                    new Dictionary<int, int>())));
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));

        cut.Find("button[aria-label=Filters]").Click();
        OpenMoreFilters(cut);
        cut.WaitForAssertion(() => Assert.Contains("Staggered Brackets (7)", cut.Markup));

        cut.Find(".srp-badge-opt").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(new[] { "staggered_bracket" }, _lastQuery!.Badges);
            Assert.Contains("Staggered Brackets", cut.Find(".srp-chip-row").TextContent);
        });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-009")]
    public async Task RiseIsADebutMixBetweenTheTwoPhoenixesAndRiseArcadeIsNone()
    {
        var cut = await OpenTheDebutMixFilter(MixEnum.Phoenix2);

        Assert.Equal("Phoenix 2, Rise, Phoenix, XX", string.Join(", ", ModernDebutChips(cut)
            .Select(c => c.TextContent.Trim())));
        Assert.DoesNotContain(cut.FindAll(".srp-facet-chip"), c => c.TextContent.Trim() == "Rise Arcade");
    }

    [Fact]
    [Trait("Verifies", "CHARTS-004")]
    [Trait("Verifies", "CHARTS-009")]
    public async Task ADebutPickedOnRiseNarrowsTheSearchToRise()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[] { MakeResult("Ugly Dee", 21, MixEnum.Rise) }, 1,
                new ChartSearchFacetCounts(
                    new Dictionary<ChartType, int>(), new Dictionary<SongType, int>(), new Dictionary<string, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<LegacySlot, int>(),
                    new Dictionary<MixEnum, int>
                    {
                        [MixEnum.XX] = 258, [MixEnum.Phoenix] = 336, [MixEnum.Rise] = 1589, [MixEnum.Phoenix2] = 67
                    },
                    new Dictionary<ChartScoreStateFilter, int>(), new Dictionary<int, int>())));
        var cut = await OpenTheDebutMixFilter(MixEnum.Rise);

        Assert.Equal(new[] { "Phoenix 2 (67)", "Rise (1589)", "Phoenix (336)", "XX (258)" },
            ModernDebutChips(cut).Select(c => c.TextContent.Trim()));
        await ModernDebutChips(cut)[1].ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(new[] { MixEnum.Rise }, _lastQuery!.DebutMixes));
        Assert.Equal("Debut: Rise", Assert.Single(cut.FindAll(".srp-chip-row .mud-chip")).TextContent.Trim());
    }

    private async Task<IRenderedComponent<Charts>> OpenTheDebutMixFilter(MixEnum mix)
    {
        ShowEveryFilter();
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        return cut;
    }

    private static AngleSharp.Dom.IElement[] ModernDebutChips(IRenderedComponent<Charts> cut)
    {
        return cut.FindAll(".srp-era").Single(e => e.QuerySelector(".srp-era-name")?.TextContent.Trim() == "Modern")
            .QuerySelectorAll(".srp-facet-chip").ToArray();
    }

    [Fact]
    [Trait("Verifies", "CHARTS-006")]
    [Trait("Verifies", "CHARTS-010")]
    public void TheVoteFacetStaysOutOfAPhoenixFamilyMix()
    {
        ShowEveryFilter();
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Filters]").Click();
        OpenMoreFilters(cut);

        Assert.DoesNotContain("Community Vote", cut.Markup);
        Assert.Contains("Pass Difficulty", cut.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Rise, "NM, FC, PG")]
    [InlineData(MixEnum.RiseArcade, "RG, FG, TG, MG, SG, EG, UG, PG")]
    [InlineData(MixEnum.Phoenix2, "RG, FG, TG, MG, SG, EG, UG, PG")]
    [InlineData(MixEnum.Phoenix, "RG, FG, TG, MG, SG, EG, UG, PG")]
    [Trait("Verifies", "CHARTS-006")]
    public async Task ThePlateFilterOffersWhatTheMixHandsOut(MixEnum mix, string plates)
    {
        var cut = await OpenThePlateFilter(mix);

        Assert.Equal(plates, string.Join(", ", PlateChips(cut).Select(c => c.TextContent.Trim())));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-004")]
    [Trait("Verifies", "CHARTS-018")]
    public async Task AFullComboPickedOnRiseReadsThatWayInTheChipRowAndInTheTable()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[]
            {
                MakeResult("District 1", 21, MixEnum.Rise, new ChartSearchMyState(997500, PhoenixLetterGrade.SSS,
                    PhoenixPlate.UltimateGame, null, null, false, true, DateTimeOffset.Parse("2026-06-01T00:00:00Z")))
            }, 1));
        var cut = await OpenThePlateFilter(MixEnum.Rise);

        await PlateChips(cut).Single(c => c.TextContent.Trim() == "FC").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(new[] { PhoenixPlate.UltimateGame }, _lastQuery!.PhoenixPlates));
        Assert.Equal("FC", Assert.Single(cut.FindAll(".srp-chip-row .mud-chip")).TextContent.Trim());
        await cut.Find("button[aria-label=Table]").ClickAsync(new MouseEventArgs());
        Assert.Equal("FC", cut.Find("tbody tr td:last-child").TextContent.Trim());
    }

    private async Task<IRenderedComponent<Charts>> OpenThePlateFilter(MixEnum mix)
    {
        SignIn();
        ShowEveryFilter();
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        return cut;
    }

    private static IEnumerable<AngleSharp.Dom.IElement> PlateChips(IRenderedComponent<Charts> cut)
    {
        return cut.FindAll(".srp-facet")
            .Single(f => f.QuerySelector(".srp-facet-head")?.TextContent.Trim() == "Phoenix plate")
            .QuerySelectorAll(".srp-facet-chip");
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void TheStepArtistIsAlwaysOnTheCard()
    {
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, cut.FindAll(".srp-card").Count);
            Assert.NotEmpty(cut.FindAll(".srp-card-stepartist"));
        });
    }

    [Fact]
    [Trait("Verifies", "DETAILS-007")]
    [Trait("Verifies", "CHARTS-019")]
    [Trait("Verifies", "CHARTS-024")]
    [Trait("Verifies", "POPULAR-017")]
    public void OfficialPlacesDecorateCardsWithoutTouchingLegacyMixes()
    {
        var modern = MakeResult("District 1", 21);
        var legacy = MakeResult("Turkey March", 6, MixEnum.Prex3);
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { modern, legacy }, 2));
        _mediator.Setup(m => m.Send(It.Is<ScoreTracker.OfficialMirror.Contracts.Queries.GetOfficialPopularityQuery>(
                    q => q.Mix == MixEnum.Phoenix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ScoreTracker.OfficialMirror.Contracts.OfficialPopularityRecord(modern.Chart.Id, 213, null,
                    Array.Empty<int>())
            });

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));

        cut.Find(".srp-card-link").Click();

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.FindComponent<ChartDetailsDialog>().Instance;
            Assert.Equal(213, dialog.OfficialPlace);
            Assert.Equal(1, dialog.OfficialFolderPlace);
        });
        Assert.Equal(new[] { ((int?)1, true), (null, false) }, _mediator.Invocations
            .Select(i => i.Arguments[0]).OfType<SearchChartsQuery>().Select(q => (q.Page, q.IncludeScoreCounts)));
        Assert.DoesNotContain("most played", cut.Markup);
        _mediator.Verify(m => m.Send(It.Is<ScoreTracker.OfficialMirror.Contracts.Queries.GetOfficialPopularityQuery>(
            q => q.Mix == MixEnum.Prex3), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-015")]
    [Trait("Verifies", "CHARTS-017")]
    public void DensityCyclesCardsStickersAndTableAndPersists()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));

        cut.Find("button[aria-label=Compact]").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, cut.FindAll(".tier-chart-card-compact").Count);
            Assert.Empty(cut.FindAll(".srp-card"));
            Assert.Single(cut.FindAll(".tier-card-grid.tier-card-grid-compact"));
        });
        _uiSettings.Verify(u => u.SetSetting("Density__Charts", "Compact", It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.All(cut.FindAll("a.tier-chart-card"),
            a => Assert.StartsWith("/Charts/phoenix/", a.GetAttribute("href")));

        cut.Find("button[aria-label=Table]").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-table")));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-018")]
    public void TableHeadersCarryTheSortAndTheSortChipRetires()
    {
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));
        cut.Find("button[aria-label=Table]").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-table")));

        var npsHeader = cut.FindAll("th").Single(h => h.TextContent.Trim().StartsWith("NPS"));
        npsHeader.Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(ChartSearchSort.Nps, _lastQuery!.Sort);
            var sorted = cut.Find(".srp-th-sorted");
            Assert.StartsWith("NPS", sorted.TextContent.Trim());
        });
        Assert.DoesNotContain("⇅", cut.Find(".srp-chip-row").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-018")]
    public async Task AChartWithNoScoringLevelLeavesItsCellBlankInTheTable()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(
                new[] { MakeResult("Measured", 17), MakeResult("Nobody Near", 17) with { ScoringLevel = null } }, 2));
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".srp-card").Count));

        await cut.Find("button[aria-label=Table]").ClickAsync(new MouseEventArgs());

        var column = cut.FindAll(".srp-table th").ToList().FindIndex(h => h.TextContent.Trim() == "Scoring level");
        Assert.Equal(new[] { "21.4", "" },
            cut.FindAll(".srp-table tbody tr").Select(row => row.Children[column].TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-018")]
    public async Task ABpmThatChangesReadsAsItsSlowestAndItsFastestInTheTable()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult("District 1", 21, bpm: Bpm.From(100, 440)) }, 1));
        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));

        await cut.Find("button[aria-label=Table]").ClickAsync(new MouseEventArgs());

        Assert.Contains("100 ~ 440", cut.FindAll(".srp-table td").Select(cell => cell.TextContent));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-001")]
    public void ThePageSearchesTheSelectedMix()
    {
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(MixEnum.Phoenix, _lastQuery!.Mix));
        Assert.Empty(cut.FindAll(".srp-chip-row .mud-chip"));
    }

    private void SeedVersions(params (string Name, int Order)[] versions)
    {
        SeedVersions(1, versions);
    }

    private void SeedVersions(int chartCount, params (string Name, int Order)[] versions)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMixVersionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(versions.Select(v => new MixVersionRecord(MixEnum.Phoenix, v.Name, null, v.Order, chartCount)).ToArray());
    }

    private void SeedVersionCounts(params (string Name, int Count)[] counts)
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[] { MakeResult("District 1", 21) }, 1,
                new ChartSearchFacetCounts(
                    new Dictionary<ChartType, int>(), new Dictionary<SongType, int>(), new Dictionary<string, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<LegacySlot, int>(),
                    new Dictionary<MixEnum, int>(), new Dictionary<ChartScoreStateFilter, int>(),
                    new Dictionary<int, int>(),
                    Versions: counts.ToDictionary(c => c.Name, c => c.Count))));
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    [Trait("Verifies", "CHARTS-006")]
    public async Task VersionFacetHidesOnAMixWithASinglePatch()
    {
        ShowEveryFilter();
        SeedVersions(("Release", 10));
        SeedVersionCounts(("Release", 812));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Contains("Debut mix", cut.Markup));

        Assert.Empty(cut.FindAll(".srp-through-select"));
        Assert.DoesNotContain(cut.FindAll(".srp-facet-chip"), c => c.TextContent.Trim().StartsWith("vRelease"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    public async Task VersionChipsCarryCountsAndTheThroughSelectPicksEverythingUpToTheChoice()
    {
        ShowEveryFilter();
        SeedVersions(("1.00.0", 10), ("1.01.0", 20), ("2.00.0", 30));
        SeedVersionCounts(("1.00.0", 300), ("1.01.0", 53), ("2.00.0", 107));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-through-select")));

        Assert.Contains(cut.FindAll(".srp-facet-chip"), c => c.TextContent.Replace(" ", "").Contains("v1.01.0") && c.TextContent.Contains("53"));
        Assert.Contains(cut.FindAll(".srp-era-name"), e => e.TextContent.Trim() == "v2.x");

        await cut.Find(".srp-through-select").ChangeAsync(new ChangeEventArgs { Value = "1.01.0" });

        cut.WaitForAssertion(() => Assert.Equal(new[] { "1.00.0", "1.01.0" }, _lastQuery!.Versions));
        Assert.Contains(cut.FindAll(".srp-chip"), c => c.TextContent.Contains("Through v1.01.0"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    public async Task DebutsOnlyToggleNarrowsTheQueryAndReadsAsAChip()
    {
        ShowEveryFilter();
        SeedVersions(("1.00.0", 10), ("1.01.0", 20));
        SeedVersionCounts(("1.00.0", 300), ("1.01.0", 53));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-debut-toggle")));

        await cut.Find(".srp-debut-toggle").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.True(_lastQuery!.DebutsOnly));
        Assert.Contains(cut.FindAll(".srp-chip"), c => c.TextContent.Contains("Debuts only"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-010")]
    public void ADebutFlagInTheUrlNarrowsTheQueryAndReadsAsAChip()
    {
        SeedVersions(("1.00.0", 10), ("1.01.0", 20));

        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?Debut=1");
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.True(_lastQuery!.DebutsOnly));
        Assert.Contains("Debuts only", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "VERSION-010")]
    [Trait("Verifies", "CHARTS-002")]
    public void AVersionInTheUrlFiltersTheQueryAndReadsAsAChip()
    {
        SeedVersions(("1.00.0", 10), ("1.01.0", 20));

        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?Version=1.01.0");
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(new[] { "1.01.0" }, _lastQuery!.Versions));
        Assert.Contains("v1.01.0", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "VERSION-010")]
    public void ASharedLinkWithAThroughSelectionReadsAsOneChipBeforeTheDrawerEverOpens()
    {
        SeedVersions(("1.00.0", 10), ("1.01.0", 20), ("2.00.0", 30));

        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?Version=1.00.0,1.01.0");
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(new[] { "1.00.0", "1.01.0" }, _lastQuery!.Versions));
        var chips = cut.FindAll(".srp-chip").Select(c => c.TextContent.Trim()).ToArray();
        Assert.Single(chips, c => c.Contains("Through v1.01.0"));
        Assert.DoesNotContain(chips, c => c.Contains("v1.00.0"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    public async Task NonNumericVersionNamesNeverBecomeHeaders()
    {
        ShowEveryFilter();
        SeedVersions(("1.00.0", 10), ("1.21.0", 20), ("JE", 30));
        SeedVersionCounts(("1.00.0", 1800), ("1.21.0", 15), ("JE", 42));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-through-select")));

        Assert.Empty(cut.FindAll(".srp-era-name"));
        Assert.Contains(cut.FindAll(".srp-facet-chip"), c => c.TextContent.Contains("vJE"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    public async Task TwoMajorsGetHeadersAndAnUnnumberedNameRidesUnlabelled()
    {
        ShowEveryFilter();
        SeedVersions(("1.00.0", 10), ("2.00.0", 20), ("JE", 30));
        SeedVersionCounts(("1.00.0", 1800), ("2.00.0", 107), ("JE", 42));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-through-select")));

        var headers = cut.FindAll(".srp-era-name").Select(e => e.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "v1.x", "v2.x" }, headers);
        Assert.Contains(cut.FindAll(".srp-facet-chip"), c => c.TextContent.Contains("vJE"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    [Trait("Verifies", "CHARTS-006")]
    public async Task VersionFacetHidesUntilSomeChartCarriesAPatch()
    {
        ShowEveryFilter();
        SeedVersions(0, ("1.00.0", 10), ("1.01.0", 20));
        SeedVersionCounts();

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Contains("Debut mix", cut.Markup));

        Assert.Empty(cut.FindAll(".srp-through-select"));
    }

    private void SeedChannels(params Channel[] channels)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMixChannelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(channels.Select(c => new MixChannelRecord(MixEnum.Phoenix, c, 1, 1)).ToArray());
    }

    private void SeedChannelCounts(params (Channel Channel, int Count)[] counts)
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(() => new ChartSearchResultPage(new[] { MakeResult("Nostalgia", 21) }, 1,
                new ChartSearchFacetCounts(
                    new Dictionary<ChartType, int>(), new Dictionary<SongType, int>(), new Dictionary<string, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<TierListCategory, int>(),
                    new Dictionary<TierListCategory, int>(), new Dictionary<LegacySlot, int>(),
                    new Dictionary<MixEnum, int>(), new Dictionary<ChartScoreStateFilter, int>(),
                    new Dictionary<int, int>(),
                    Channels: counts.ToDictionary(c => c.Channel, c => c.Count))));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-010")]
    public async Task ChannelChipsCarryCountsInTheGamesOrderAndAPickNarrowsTheQuery()
    {
        ShowEveryFilter();
        SeedChannels(Channel.Original, Channel.KPop, Channel.WorldMusic, Channel.Xross);
        SeedChannelCounts((Channel.Original, 2997), (Channel.KPop, 219), (Channel.WorldMusic, 1088), (Channel.Xross, 371));

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".srp-channel-chip")));

        var chips = cut.FindAll(".srp-channel-chip").Select(c => c.TextContent.Trim()).ToArray();
        Assert.StartsWith("Channel: Original", chips[0]);
        Assert.StartsWith("Channel: K-Pop", chips[1]);
        Assert.Contains("219", chips[1]);
        Assert.Equal(4, chips.Length);

        await cut.FindAll(".srp-channel-chip")[1].ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(new[] { Channel.KPop }, _lastQuery!.Channels));
        Assert.Contains(cut.FindAll(".srp-chip"), c => c.TextContent.Contains("K-Pop"));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-003")]
    [Trait("Verifies", "CHARTS-006")]
    public async Task ChannelFacetHidesOnAMixWhoseSongsCarryNoChannel()
    {
        ShowEveryFilter();
        SeedChannels();
        SeedChannelCounts();

        var cut = RenderComponent<Charts>();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".srp-card")));
        await cut.Find("button[aria-label=Filters]").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Contains("Debut mix", cut.Markup));

        Assert.Empty(cut.FindAll(".srp-channel-chip"));
        Assert.DoesNotContain(cut.FindAll(".srp-facet-head"), h => h.TextContent.Trim() == "Channel");
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-011")]
    [Trait("Verifies", "CHARTS-002")]
    public void AChannelInTheUrlFiltersTheQueryAndReadsAsAChip()
    {
        SeedChannels(Channel.Original, Channel.KPop, Channel.Xross);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/Charts?Channel=KPop,Xross");
        var cut = RenderComponent<Charts>();

        cut.WaitForAssertion(() => Assert.Equal(new[] { Channel.KPop, Channel.Xross }, _lastQuery!.Channels));
        Assert.Contains("K-Pop", cut.Markup);
        Assert.Contains("Xross", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task ChartDetailsGoesThroughThePageOfResultsAndWhatIsChangedThereShowsOnTheCards()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        SignIn();
        var page = new ChartSearchResultPage([MakeResult("District 1", 21), MakeResult("Bee", 23)], 2);
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(page);
        var cut = RenderComponent<Charts>();
        await cut.Find(".srp-card-link").ClickAsync(new MouseEventArgs());
        Assert.Equal(["District 1", "Bee"], cut.Handed());
        var bee = page.Results[1].Chart;

        await cut.SaveInDetailsAsync(bee, 991_204, PhoenixPlate.SuperbGame);
        await cut.ListedAsync(bee, ChartListType.ToDo, true);
        await cut.ListedAsync(bee, ChartListType.Favorite, true);

        var (first, second) = (cut.FindComponents<ChartSearchCard>()[0], cut.FindComponents<ChartSearchCard>()[1]);
        Assert.Contains("991,204", second.Markup);
        Assert.DoesNotContain("991,204", first.Markup);
        Assert.Equal((true, true, false, false), (second.Instance.IsToDo, second.Instance.IsFavorite, first.Instance.IsToDo, first.Instance.IsFavorite));
        _mediator.Verify(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        _mediator.Verify(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-024")]
    public async Task ALetterSavedInChartDetailsOnXxStandsOnItsCard()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        SignIn();
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.XX);
        var result = MakeResult("District 1", 21, MixEnum.XX);
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartSearchResultPage([result], 1));
        var cut = RenderComponent<Charts>();
        await cut.Find(".srp-card-link").ClickAsync(new MouseEventArgs());

        await cut.ScoredAsync(result.Chart, new OwnBest(null, new XXChartAttempt(XXLetterGrade.S, true, 12_640_500, DateTimeOffset.UnixEpoch)));

        Assert.Equal((XXLetterGrade.S, 12_640_500, true), (cut.FindComponent<ChartSearchCard>().Instance.Result.My!.LegacyGrade, cut.FindComponent<ChartSearchCard>().Instance.Result.My!.LegacyScore, cut.FindComponent<ChartSearchCard>().Instance.Result.My!.IsBroken));
    }
}
