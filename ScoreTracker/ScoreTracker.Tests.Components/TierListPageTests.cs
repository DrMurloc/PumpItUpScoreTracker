using System.Text.RegularExpressions;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.TierLists;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class TierListPageTests : ComponentTestBase
{
    private const string RiseName = "Channel: R!SE Vol.1";

    private const string FilterSettingsKey = "ChartSkills__Settings";

    private static readonly Guid Me = Guid.NewGuid();

    private bool _signedIn = true;

    [Fact]
    [Trait("Verifies", "CTIER-001")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task ARiseFolderShowsItsScoreDifficultyAndItsPassesInFolder()
    {
        var hard = RiseHalfDouble("Hard to score");
        var easy = RiseHalfDouble("Easy to score");
        var cut = RenderRiseFolder(new[] { hard, easy });

        var sections = cut.FindAll(".tier-section-header").Select(s => s.TextContent.Trim()).ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("Easy", sections[0]);
        Assert.Contains("Hard", sections[1]);

        await cut.Find("button[aria-label='Folder Stats']").ClickAsync(new MouseEventArgs());

        var passes = Assert.Single(cut.FindAll(".tier-cohort-bar"));
        Assert.Contains("Passes in Folder", passes.TextContent);
        Assert.Contains("75%", passes.TextContent);
        Assert.Contains("You: 1 · similar players average 1.5", passes.TextContent);
    }

    [Fact]
    [Trait("Verifies", "FSTATS-002")]
    public async Task ARiseFoldersLampsAreRisesOwnLetters()
    {
        Assert.Equal(new[] { "Pass 2/2", "AA 2/2", "S 2/2", "SS 1/2", "SSS 0/2", "PG 0/2" },
            await LampsOf(MixEnum.Rise, ChartType.HalfDouble));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "FSTATS-002")]
    public async Task TheOtherMixesKeepAllTwelveLamps(MixEnum mix)
    {
        Assert.Equal(new[]
        {
            "Pass 2/2", "AA 2/2", "AA+ 2/2", "AAA 2/2", "AAA+ 1/2", "S 1/2", "S+ 0/2", "SS 0/2", "SS+ 0/2", "SSS 0/2",
            "SSS+ 0/2", "PG 0/2"
        }, await LampsOf(mix, ChartType.Double));
    }

    [Fact]
    [Trait("Verifies", "TIERS-010")]
    [Trait("Verifies", "SCLVL-008")]
    public void GroupedByScoringLevelAChartReadAtItsListedLevelSitsUnderIt()
    {
        var charts = new[]
        {
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Nobody Near"),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Measured")
        };
        UiSettings.Setup(s => s.GetSetting("TierLists__GroupBy", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync("Scoring Level");
        Mediator.Setup(m => m.Send(new GetChartScoringLevelsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [charts[0].Id] = 24, [charts[1].Id] = 22.6 });

        var cut = RenderFolder(MixEnum.Phoenix2, charts);

        var sections = cut.FindAll(".tier-section").Select(s => s.TextContent).ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("22.6", sections[0]);
        Assert.Contains("24.0", sections[1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-028")]
    [Trait("Verifies", "TIERS-026")]
    public async Task ThePageSaysItHasOpenedWithItsFirstListAndTakesThatBackForNoLaterOne(bool signedIn)
    {
        _signedIn = signedIn;
        var charts = new[]
        {
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Conflict"),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Digitalis") with { Level = 25 }
        };
        Mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(
                new[] { new SongTierListEntry("Final", charts[1].Id, TierListCategory.Medium, 0) }, false));
        var first = HoldTheList();

        var cut = RenderFolder(MixEnum.Phoenix2, charts);

        Assert.Single(cut.FindAll(".patience-card"));
        Assert.Empty(cut.FindAll("[data-island-ready]"));
        Assert.Empty(TitlesOf(cut));

        first.SetResult();
        cut.WaitForState(() => cut.FindAll(".tier-chart-card").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Single(cut.FindAll(".tier-page[data-island-ready]"));
        Assert.Equal(new[] { "D24 Tier List — Phoenix 2 | PIU Scores" }, TitlesOf(cut));

        var second = HoldTheList();
        var changing = cut.Find("button[aria-label='Next Folder']").ClickAsync(new MouseEventArgs());
        cut.WaitForState(() => cut.FindAll(".patience-card").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Single(cut.FindAll(".tier-page[data-island-ready]"));

        second.SetResult();
        await changing;
        cut.WaitForState(() => cut.FindAll(".tier-chart-card").Count == 1, TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { "D25 Tier List — Phoenix 2 | PIU Scores" }, TitlesOf(cut));
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    public void InAFolderTheMixDoesNotHoldTheTabReadsPiuTierList()
    {
        var cut = RenderFolder(MixEnum.Phoenix2,
            new[] { ChartOn(MixEnum.Phoenix2, ChartType.Double, "Conflict") with { Level = 23 } });

        Assert.Equal(new[] { "PIU Tier List" }, TitlesOf(cut));
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    public void OnAMixWithLegacyScoringTheTabReadsPiuTierList()
    {
        _signedIn = false;
        var chart = ChartOn(MixEnum.XX, ChartType.Double, "Conflict");
        Mediator.Setup(m => m.Send(new GetCommunityTierListQuery(MixEnum.XX), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Community", chart.Id, TierListCategory.Medium, 0) });

        var cut = RenderFolder(MixEnum.XX, new[] { chart });

        Assert.Single(cut.FindAll(".tier-chart-card"));
        Assert.Equal(new[] { "PIU Tier List" }, TitlesOf(cut));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-001")]
    public async Task BackAndForwardShowTheFolderAndListOfTheAddressInOneReadAndAddNoStep(bool signedIn)
    {
        _signedIn = signedIn;
        var charts = OnePerLevel(MixEnum.Phoenix2, 23, 24, 25);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        await PressNextFolder(cut);
        AssertShows(cut, 25, "Score");
        var steps = Steps();

        Step("/TierLists/Double/24?TierListType=Score");
        AssertShows(cut, 24, "Score");
        Step("/TierLists/Double/25?TierListType=Score");
        AssertShows(cut, 25, "Score");
        Step("/TierLists/Double/23?TierListType=PG");
        AssertShows(cut, 23, "PG");

        Assert.Equal(steps, Steps());
        Mediator.Verify(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(5));
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    public async Task QuickStepsBackEndOnTheLastAddressWhenAnEarlierListComesInLate()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 23, 24, 25);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        var late = new TaskCompletionSource<TierListResult>();
        Mediator.Setup(m => m.Send(It.Is<GetBlendedTierListQuery>(q => q.Level == 25), It.IsAny<CancellationToken>()))
            .Returns(late.Task);
        var pressing = PressNextFolder(cut);

        Step("/TierLists/Double/24?TierListType=Score");
        Step("/TierLists/Double/23?TierListType=Score");
        AssertShows(cut, 23, "Score");
        late.SetResult(Ranked(charts));
        await pressing;

        AssertShows(cut, 23, "Score");
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    public async Task AStepOutOfAListThatIsStillLoadingKeepsThePageWhateverTheDroppedReadThrows()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 23, 24, 25);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        Mediator.Setup(m => m.Send(It.Is<GetBlendedTierListQuery>(q => q.Level != 23), It.IsAny<CancellationToken>()))
            .Returns((IRequest<TierListResult> _, CancellationToken dropped) =>
            {
                var reading = new TaskCompletionSource<TierListResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                dropped.Register(() => reading.SetException(
                    new InvalidOperationException("A severe error occurred on the current command.")));
                return reading.Task;
            });
        var pressing = PressNextFolder(cut);

        Step("/TierLists/Double/24?TierListType=Score");
        Step("/TierLists/Double/23?TierListType=Score");
        await pressing;

        AssertShows(cut, 23, "Score");
        RanksEverything(charts);
        await PressNextFolder(cut);
        AssertShows(cut, 24, "Score");
    }

    [Fact]
    [Trait("Verifies", "PAGE-008")]
    public async Task AReadThatFailsByItselfIsStillAFailure()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 24, 25);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        Mediator.Setup(m => m.Send(It.Is<GetBlendedTierListQuery>(q => q.Level == 25), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("The database is gone."));

        await Assert.ThrowsAsync<InvalidOperationException>(() => PressNextFolder(cut));
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    [Trait("Verifies", "TIERS-025")]
    public async Task AStepBackToAListTheViewDoesNotOfferShowsItOnCommunityAndForgetsNoView()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 24);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        await PickList(cut, "Pass");
        await PressView(cut, "Personalized");
        AssertShows(cut, 24, "PUMBILITY");
        Assert.Equal("Personalized", PickedView(cut));
        UiSettings.Invocations.Clear();

        Step("/TierLists/Double/24?TierListType=Pass");

        AssertShows(cut, 24, "Pass");
        Assert.Equal("Community", PickedView(cut));
        UiSettings.Verify(s => s.SetSetting("TierLists__GroupBy", It.Is<string>(v => v != "Personalized"),
            It.IsAny<CancellationToken>()), Times.Never);

        Step("/TierLists/Double/24?TierListType=PUMBILITY");

        AssertShows(cut, 24, "PUMBILITY");
        Assert.Equal("Personalized", PickedView(cut));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-001")]
    [Trait("Verifies", "TIERS-028")]
    public void TheBareAddressOpensTheLastFolderAndIsRewrittenInPlace(bool signedIn)
    {
        _signedIn = signedIn;
        var charts = OnePerLevel(MixEnum.Phoenix2, 23, 24);
        RanksEverything(charts);
        Remembers("TierLists__ChartType", "Double");
        Remembers("TierLists__Level", "23");
        Remembers("TierLists__ListType", "Score");

        var cut = RenderFolder(MixEnum.Phoenix2, charts, "/TierLists");

        AssertShows(cut, 23, "Score");
        Assert.Equal("/TierLists/Double/23?TierListType=Score", Assert.Single(JSInterop.Invocations["history.replaceState"]).Arguments[2]);
        Assert.Equal(0, Steps());
        Assert.Equal("/TierLists", Assert.Single(Services.GetRequiredService<FakeNavigationManager>().History).Uri);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-025")]
    public async Task TheFolderSomebodyStepsToIsTheOneRememberedForTheNextVisit(bool signedIn)
    {
        _signedIn = signedIn;
        var charts = OnePerLevel(MixEnum.Phoenix2, 24, 25);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        AssertShows(cut, 24, "Score");
        UiSettings.Invocations.Clear();

        await PressNextFolder(cut);

        AssertShows(cut, 25, "Score");
        UiSettings.Verify(s => s.SetSetting("TierLists__Level", "25", It.IsAny<CancellationToken>()), Times.Once);
        UiSettings.Verify(s => s.SetSetting("TierLists__ChartType", "Double", It.IsAny<CancellationToken>()), Times.Once);
    }

    private void Remembers(string setting, string value) =>
        UiSettings.Setup(s => s.GetSetting(setting, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(value);

    [Fact]
    [Trait("Verifies", "TIERS-017")]
    public async Task ACardsJacketOpensThatChartsDetailsOnTheMixInViewAndTheWorldBoard()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 24);
        RanksEverything(charts);
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        cut.WaitForState(() => cut.FindAll(".tier-chart-card-jacket").Count == 1);
        Assert.False(cut.FindComponent<ChartDetailsDialog>().Instance.Visible);

        await cut.Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());

        var details = cut.FindComponent<ChartDetailsDialog>().Instance;
        Assert.Equal((true, charts[0].Id, MixEnum.Phoenix2, ChartLeaderboardScopes.LeaderboardScope.World), (details.Visible, details.Chart!.Id, details.Mix, details.BoardScope));
    }

    [Fact]
    [Trait("Verifies", "DLIMG-001")]
    public async Task DownloadOpensItsDialogAndTheFileComesOnlyOncePressedThere()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 24);
        RanksEverything(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListShareCardQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([1]);
        var browser = JSInterop.SetupModule("./js/helpers.js");
        browser.Mode = JSRuntimeMode.Loose;
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        cut.WaitForState(() => cut.FindAll(".tier-chart-card-jacket").Count == 1);

        await cut.Find("button[aria-label=Download]").ClickAsync(new MouseEventArgs());
        var dialog = cut.FindComponent<ShareCardSettingsDialog>().Instance;
        Assert.True(dialog.Visible);
        Assert.Matches("^TierList_Phoenix2_Double24_.+[.]png$", dialog.FileName);
        Assert.Empty(browser.Invocations);

        await cut.InvokeAsync(() => dialog.OnDownload.InvokeAsync(new ShareCardDownloadRequest(ShareCardOptions.Default, _ => { }, CancellationToken.None)));

        Assert.Equal(dialog.FileName, Assert.Single(browser.Invocations["downloadFileFromStream"]).Arguments[0]);
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    [Trait("Verifies", "TIERS-021")]
    public async Task OnAMixWithLegacyScoringTheBareAddressGoesBackToTheFolderItOpenedOn()
    {
        _signedIn = false;
        var charts = OnePerLevel(MixEnum.XX, 18, 19, 20);
        Mediator.Setup(m => m.Send(new GetCommunityTierListQuery(MixEnum.XX), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select(c => new SongTierListEntry("Community", c.Id, TierListCategory.Medium, 0)).ToArray());
        var cut = RenderFolder(MixEnum.XX, charts);
        Assert.Equal(new[] { "Song 18" }, Listed(cut));
        await PressNextFolder(cut);
        await PressNextFolder(cut);
        Assert.Equal(new[] { "Song 20" }, Listed(cut));

        Step("/TierLists/Double/19?TierListType=Community");
        cut.WaitForAssertion(() => Assert.Equal(new[] { "Song 19" }, Listed(cut)));
        Step("/TierLists");
        cut.WaitForAssertion(() => Assert.Equal(new[] { "Song 18" }, Listed(cut)));
    }

    [Fact]
    [Trait("Verifies", "TIERS-025")]
    public void LeavingForAnotherPageReadsAndRemembersNoFolder()
    {
        var charts = OnePerLevel(MixEnum.Phoenix2, 24);
        RanksEverything(charts);
        RenderFolder(MixEnum.Phoenix2, charts);
        UiSettings.Invocations.Clear();

        Step("/Charts/phoenix-2/song-24/d24");
        Step("/Charts");

        UiSettings.Verify(s => s.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Chart[] OnePerLevel(MixEnum mix, params int[] levels)
    {
        return levels.Select(level => ChartOn(mix, ChartType.Double, $"Song {level}") with { Level = level }).ToArray();
    }

    private static TierListResult Ranked(Chart[] charts)
    {
        return new TierListResult(
            charts.Select(c => new SongTierListEntry("Final", c.Id, TierListCategory.Medium, 0)).ToArray(), false, PeerCount: 9);
    }

    private void RanksEverything(Chart[] charts)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Ranked(charts));
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityFoldersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PumbilityFolderRecord>());
    }

    private void Step(string address)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
    }

    private int Steps()
    {
        return JSInterop.Invocations["history.pushState"].Count;
    }

    private static Task PressNextFolder(IRenderedComponent<ChartSkills> cut)
    {
        return cut.Find("button[aria-label='Next Folder']").ClickAsync(new MouseEventArgs());
    }

    private static Task PressView(IRenderedComponent<ChartSkills> cut, string view)
    {
        return cut.FindAll(".tier-views-group button").Single(b => b.TextContent.Trim() == view).ClickAsync(new MouseEventArgs());
    }

    private static string PickedView(IRenderedComponent<ChartSkills> cut)
    {
        return Assert.Single(cut.FindAll(".tier-views-group .mud-button-filled")).TextContent.Trim();
    }

    private static MudSelect<string> RankedBy(IRenderedComponent<ChartSkills> cut)
    {
        return cut.FindComponents<MudSelect<string>>().Single(s => s.Instance.Label == "Ranked by").Instance;
    }

    private static Task PickList(IRenderedComponent<ChartSkills> cut, string list)
    {
        return cut.InvokeAsync(() => RankedBy(cut).ValueChanged.InvokeAsync(list));
    }

    private void AssertShows(IRenderedComponent<ChartSkills> cut, int level, string list)
    {
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(new[] { $"Song {level}" }, Listed(cut));
            Assert.Equal(list, RankedBy(cut).Value);
            Assert.Equal(new[] { $"D{level} Tier List — Phoenix 2 | PIU Scores" }, TitlesOf(cut));
        });
    }

    private TaskCompletionSource HoldTheList()
    {
        var held = new TaskCompletionSource();
        UiSettings.Setup(s => s.SetSetting("TierLists__ListType", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(held.Task);
        return held;
    }

    private string[] TitlesOf(IRenderedFragment cut)
    {
        return cut.FindComponents<PageTitle>().Select(t => Render(t.Instance.ChildContent!).Markup).ToArray();
    }

    [Theory]
    [InlineData("Comfortable", ".tier-chart-card-jacket .rise-mark", ".tier-chart-card")]
    [InlineData("Compact", ".tier-chart-card-compact-jacket .rise-mark", ".tier-chart-card-compact")]
    [InlineData("Table", "td:nth-child(2) .rise-mark", ".tier-table tbody tr")]
    [Trait("Verifies", "TIERS-013")]
    [Trait("Verifies", "CHANNEL-015")]
    public void InEveryDensityOnlyAChartThatNeedsTheLinkWearsTheRiseWordmark(string density, string mark, string chart)
    {
        _signedIn = false;
        UiSettings.Setup(s => s.GetSetting("Density__TierLists", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(density);

        var cut = RenderFolder(MixEnum.Phoenix2, Phoenix2Folder());

        Assert.Equal(4, cut.FindAll(chart).Count);
        Assert.Equal(2, cut.FindAll(".rise-mark").Count);
        Assert.All(cut.FindAll(mark), m => Assert.Equal(RiseName, m.GetAttribute("alt")));
        var marked = cut.FindAll(chart).Where(c => c.QuerySelector(mark) != null)
            .Select(c => c.GetAttribute("aria-label") ?? c.TextContent).ToArray();
        Assert.Equal(2, marked.Length);
        Assert.Contains(marked, m => m.Contains("Skybound"));
        Assert.Contains(marked, m => m.Contains("The Last Stand"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-011")]
    [Trait("Verifies", "TIERS-025")]
    public async Task TickedTheRiseFilterKeepsThoseChartsCrossedItDropsThemAndEmptyItLetsAllThrough(bool signedIn)
    {
        _signedIn = signedIn;
        var charts = Phoenix2Folder();
        var cut = RenderFolder(MixEnum.Phoenix2, charts, signedIn ? charts.Select(c => Pass(c, 961_000)).ToArray() : []);
        await OpenFilters(cut);
        Assert.Null(RiseFilter(cut).Value);
        Assert.Equal(4, Listed(cut).Length);

        await SetRiseFilter(cut, true);

        Assert.Equal(new[] { "Skybound", "The Last Stand" }, Listed(cut));
        Assert.Equal(new[] { RiseName }, Chips(cut));
        Assert.Equal("1", cut.Find(".mud-badge").TextContent.Trim());
        UiSettings.Verify(s => s.SetSetting(FilterSettingsKey,
            It.Is<string>(saved => saved.Contains("\"NeedsRiseLink\":true")), It.IsAny<CancellationToken>()), Times.Once);

        await SetRiseFilter(cut, false);

        Assert.Equal(new[] { "4NT", "Halcyon" }, Listed(cut));
        Assert.Equal(new[] { RiseName }, Chips(cut));

        await cut.Find(".mud-chip-close-button").ClickAsync(new MouseEventArgs());

        Assert.Equal(4, Listed(cut).Length);
        Assert.Empty(Chips(cut));
        Assert.Null(RiseFilter(cut).Value);
    }

    [Fact]
    [Trait("Verifies", "TIERS-011")]
    public async Task ClearFiltersClearsTheRiseFilterToo()
    {
        var charts = Phoenix2Folder();
        RememberRiseFilter(true);
        var cut = RenderFolder(MixEnum.Phoenix2, charts, charts.Select(c => Pass(c, 961_000)).ToArray());
        Assert.Equal(new[] { "Skybound", "The Last Stand" }, Listed(cut));

        await OpenFilters(cut);
        await cut.FindAll("button").Single(b => b.TextContent.Trim() == "Clear Filters").ClickAsync(new MouseEventArgs());

        Assert.Equal(4, Listed(cut).Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-011")]
    public async Task ARiseFilterRememberedFromPhoenix2IsNeitherShownNorAppliedOnPhoenix(bool remembered)
    {
        RememberRiseFilter(remembered);
        var cut = RenderFolder(MixEnum.Phoenix, new[]
        {
            ChartOn(MixEnum.Phoenix, ChartType.Double, "Halcyon", Channel.KPop),
            ChartOn(MixEnum.Phoenix, ChartType.Double, "Altale")
        });

        Assert.Equal(new[] { "Altale", "Halcyon" }, Listed(cut));
        Assert.Empty(Chips(cut));
        Assert.Empty(cut.FindAll(".mud-badge"));
        await OpenFilters(cut);
        Assert.DoesNotContain(cut.FindComponents<MudCheckBox<bool?>>(), c => c.Instance.Label == RiseName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TIERS-011")]
    [Trait("Verifies", "FSTATS-002")]
    public async Task TheRiseFilterMovesNothingTheFolderIsCountedBy(bool keep)
    {
        var charts = Phoenix2Folder();
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[0], 972_000), Pass(charts[2], 951_000));
        var bar = cut.Find(".fl-header").ToMarkup();
        await OpenFilters(cut);

        await SetRiseFilter(cut, keep);

        Assert.Equal(2, Listed(cut).Length);
        Assert.Contains("50% complete", bar);
        Assert.Equal(bar, cut.Find(".fl-header").ToMarkup());
        Assert.Contains("Pass 2/4", await Lamps(cut));
    }

    [Theory]
    [InlineData(true, new[] { "Skybound", "The Last Stand" })]
    [InlineData(false, new[] { "4NT", "Halcyon" })]
    [Trait("Verifies", "DLIMG-013")]
    public async Task ThePictureHoldsTheChartsTheRiseFilterLeaves(bool keep, string[] pictured)
    {
        var charts = Phoenix2Folder();
        RememberRiseFilter(keep);
        var cut = RenderFolder(MixEnum.Phoenix2, charts, charts.Select(c => Pass(c, 961_000)).ToArray());

        Assert.Equal(pictured, await Pictured(cut));
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public void WithoutTheLinkTheUnplayedOnesAreNotListedAndTheFolderSaysHowManyAndWhy()
    {
        var charts = Phoenix2Folder();

        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[2], 972_000), Pass(charts[3], 951_000));

        Assert.Equal(new[] { "4NT", "Halcyon" }, Listed(cut));
        Assert.Contains("50% complete*", cut.Find(".fl-header-line").TextContent);
        Assert.Equal("* 2 R!SE Vol.1 charts aren't listed. They need a linked RISE account. Show them", Note(cut));
        Assert.Empty(Chips(cut));
        Assert.Empty(cut.FindAll(".mud-badge"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public void ASingleTheyPlayedStaysListedAndProvesNothing(bool broken)
    {
        var charts = Phoenix2Folder(ChartType.Single);

        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[0], 902_000) with { IsBroken = broken });

        Assert.Equal(new[] { "4NT", "Halcyon", "Skybound" }, Listed(cut));
        Assert.Equal("* 1 R!SE Vol.1 chart isn't listed. It needs a linked RISE account. Show them", Note(cut));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(null, false)]
    [InlineData("True", null)]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public void WithTheLinkByTheirScoresOrTheirSwitchEveryChartIsListed(string? saved, bool? brokenDouble)
    {
        SaveRiseSwitch(saved);
        var charts = Phoenix2Folder();

        var cut = RenderFolder(MixEnum.Phoenix2, charts,
            brokenDouble is { } broken ? [Pass(charts[0], 702_000) with { IsBroken = broken }] : []);

        Assert.Equal(4, Listed(cut).Length);
        AssertNothingIsSaidAboutTheLink(cut);
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public void ASwitchTurnedOffWinsOverADoubleAndStillHidesNoChartWithAScore()
    {
        SaveRiseSwitch("False");
        var charts = Phoenix2Folder();

        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[0], 961_000));

        Assert.Equal(new[] { "4NT", "Halcyon", "Skybound" }, Listed(cut));
        Assert.StartsWith("* 1 R!SE Vol.1 chart isn't listed.", Note(cut));
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    public async Task ShowThemTurnsTheSwitchOnAndListsThemWithoutLeavingThePage()
    {
        var charts = Phoenix2Folder();
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[2], 972_000));
        var visited = Services.GetRequiredService<FakeNavigationManager>().History.Count;

        await cut.Find(".fl-note button").ClickAsync(new MouseEventArgs());

        Assert.Equal(4, Listed(cut).Length);
        Assert.Equal(2, cut.FindAll(".rise-mark").Count);
        AssertNothingIsSaidAboutTheLink(cut);
        UiSettings.Verify(s => s.SetSetting(RiseLink.SettingKey, "True", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(visited, Services.GetRequiredService<FakeNavigationManager>().History.Count);
    }

    [Theory]
    [InlineData(true, new[] { "Skybound", "The Last Stand" })]
    [InlineData(false, new[] { "4NT", "Halcyon" })]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "TIERS-011")]
    public void TickedOrCrossedTheRiseFilterDecidesAlone(bool ticked, string[] listed)
    {
        SaveRiseSwitch("False");
        RememberRiseFilter(ticked);

        var cut = RenderFolder(MixEnum.Phoenix2, Phoenix2Folder());

        Assert.Equal(listed, Listed(cut));
        AssertNothingIsSaidAboutTheLink(cut);
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    [Trait("Verifies", "TIERS-019")]
    public void ASignedOutVisitorIsShownEveryChartAndNoLine()
    {
        _signedIn = false;

        var cut = RenderFolder(MixEnum.Phoenix2, Phoenix2Folder());

        Assert.Equal(4, Listed(cut).Length);
        Assert.Equal(2, cut.FindAll(".rise-mark").Count);
        AssertNothingIsSaidAboutTheLink(cut);
        AssertTheSwitchIsNotRead();
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public async Task TheFolderIsCountedTheSameWhetherThoseChartsAreListedOrNot()
    {
        var charts = Phoenix2Folder();
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[2], 972_000));
        var line = cut.Find(".fl-header-line").TextContent.Replace("*", string.Empty);
        var bar = cut.Find(".fl-header .fl-spectrum").ToMarkup();
        var stats = await FolderStats(cut);
        Assert.Contains("25% complete", line);
        Assert.Contains("Pass 1/4", stats);
        Assert.Contains("You: 1 · similar players average 1.5", stats);

        await cut.Find(".fl-note button").ClickAsync(new MouseEventArgs());

        Assert.Equal(line, cut.Find(".fl-header-line").TextContent);
        Assert.Equal(bar, cut.Find(".fl-header .fl-spectrum").ToMarkup());
        Assert.Equal(stats, await FolderStats(cut));
    }

    [Fact]
    [Trait("Verifies", "DLIMG-013")]
    [Trait("Verifies", "CHANNEL-015")]
    public async Task ThePictureLeavesOutWhatThePageDoes()
    {
        var charts = Phoenix2Folder(ChartType.Single);
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[0], 902_000));

        Assert.Equal(new[] { "4NT", "Halcyon", "Skybound" }, await Pictured(cut));

        await cut.Find(".fl-note button").ClickAsync(new MouseEventArgs());

        Assert.Equal(4, (await Pictured(cut)).Length);
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    public void TheLineOnlyCountsChartsThatShowThemWouldList()
    {
        UiSettings.Setup(s => s.GetSetting(FilterSettingsKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync("""{"Completion":true}""");
        var charts = Phoenix2Folder();

        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[2], 972_000));

        Assert.Equal(new[] { "Halcyon" }, Listed(cut));
        AssertNothingIsSaidAboutTheLink(cut);
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-015")]
    [Trait("Verifies", "TIERS-017")]
    public async Task ABrokenRunRecordedOnADoubleBringsTheOthersInAtOnce()
    {
        var charts = Phoenix2Folder();
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[2], 972_000));
        Assert.Equal(new[] { "4NT", "Halcyon" }, Listed(cut));

        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Pass(charts[2], 972_000), Pass(charts[0], 702_000) with { IsBroken = true } });
        await cut.InvokeAsync(() => cut.FindComponent<ChartDetailsDialog>().Instance.OnScoreRecorded.InvokeAsync());

        Assert.Equal(4, Listed(cut).Length);
        AssertNothingIsSaidAboutTheLink(cut);
    }

    [Fact]
    [Trait("Verifies", "TIERS-011")]
    public void OnAMixWithoutTheChannelTheSwitchIsNotRead()
    {
        RenderFolder(MixEnum.Phoenix, new[]
        {
            ChartOn(MixEnum.Phoenix, ChartType.Double, "Halcyon", Channel.KPop),
            ChartOn(MixEnum.Phoenix, ChartType.Double, "Altale")
        });

        AssertTheSwitchIsNotRead();
    }

    private async Task<string[]> LampsOf(MixEnum mix, ChartType type)
    {
        var charts = new[] { ChartOn(mix, type, "First"), ChartOn(mix, type, "Second") };
        return await Lamps(RenderFolder(mix, charts, Pass(charts[0], 972_000), Pass(charts[1], 951_000)));
    }

    private static async Task<string[]> Lamps(IRenderedComponent<ChartSkills> cut)
    {
        await cut.Find("button[aria-label='Folder Stats']").ClickAsync(new MouseEventArgs());

        return cut.FindAll(".lamp-chip")
            .Select(l => $"{l.Children[0].TextContent.Trim()} {l.Children[1].TextContent.Trim()}").ToArray();
    }

    private static Chart[] Phoenix2Folder(ChartType type = ChartType.Double)
    {
        return new[]
        {
            ChartOn(MixEnum.Phoenix2, type, "Skybound", Channel.RiseVol1),
            ChartOn(MixEnum.Phoenix2, type, "The Last Stand", Channel.RiseVol1),
            ChartOn(MixEnum.Phoenix2, type, "Halcyon", Channel.Original),
            ChartOn(MixEnum.Phoenix2, type, "4NT")
        };
    }

    private void SaveRiseSwitch(string? saved)
    {
        UiSettings.Setup(s => s.GetSetting(RiseLink.SettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(saved);
    }

    private void AssertTheSwitchIsNotRead()
    {
        UiSettings.Verify(s => s.GetSetting(RiseLink.SettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    private static void AssertNothingIsSaidAboutTheLink(IRenderedComponent<ChartSkills> cut)
    {
        Assert.Empty(cut.FindAll(".fl-star"));
        Assert.Empty(cut.FindAll(".fl-note"));
    }

    private static string Note(IRenderedComponent<ChartSkills> cut)
    {
        return Regex.Replace(cut.Find(".fl-note").TextContent, @"\s+", " ").Trim();
    }

    private static async Task<string> FolderStats(IRenderedComponent<ChartSkills> cut)
    {
        var lamps = string.Join(", ", await Lamps(cut));
        var passes = string.Join(", ", cut.FindAll(".tier-cohort-bar").Select(b => b.TextContent.Trim()));
        return $"{lamps} | {passes}";
    }

    private void RememberRiseFilter(bool? ticked)
    {
        UiSettings.Setup(s => s.GetSetting(FilterSettingsKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync($"{{\"NeedsRiseLink\":{ticked?.ToString().ToLowerInvariant() ?? "null"}}}");
    }

    private static Task OpenFilters(IRenderedComponent<ChartSkills> cut)
    {
        return cut.Find("button[aria-label='Filters and Columns']").ClickAsync(new MouseEventArgs());
    }

    private static MudCheckBox<bool?> RiseFilter(IRenderedComponent<ChartSkills> cut)
    {
        return cut.FindComponents<MudCheckBox<bool?>>().Single(c => c.Instance.Label == RiseName).Instance;
    }

    private static Task SetRiseFilter(IRenderedComponent<ChartSkills> cut, bool? ticked)
    {
        return cut.InvokeAsync(() => RiseFilter(cut).ValueChanged.InvokeAsync(ticked));
    }

    private static string[] Listed(IRenderedComponent<ChartSkills> cut)
    {
        return cut.FindAll(".tier-chart-card-name").Select(n => n.TextContent.Trim())
            .OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    private static string[] Chips(IRenderedComponent<ChartSkills> cut)
    {
        return cut.FindAll(".tier-filter-chips .mud-chip").Select(c => c.TextContent.Trim()).ToArray();
    }

    private async Task<string[]> Pictured(IRenderedComponent<ChartSkills> cut)
    {
        var cards = new List<TierListShareCard>();
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListShareCardQuery>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest<byte[]> query, CancellationToken _) => cards.Add(((GetTierListShareCardQuery)query).Card))
            .ReturnsAsync(new byte[] { 1 });
        var dialog = cut.FindComponent<ShareCardSettingsDialog>().Instance;

        cards.Add((await cut.InvokeAsync(() => dialog.SampleBuilder!(ShareCardOptions.Default)))!);
        await cut.InvokeAsync(() => dialog.OnDownload.InvokeAsync(
            new ShareCardDownloadRequest(ShareCardOptions.Default, _ => { }, CancellationToken.None)));

        var pictures = cards.Select(card => card.Rows.SelectMany(row => row.Tiles)
            .Select(tile => Uri.UnescapeDataString(Path.GetFileNameWithoutExtension(tile.JacketUrl)))
            .OrderBy(song => song, StringComparer.Ordinal).ToArray()).ToArray();
        Assert.Equal(2, pictures.Length);
        Assert.Equal(pictures[0], pictures[1]);
        return pictures[1];
    }

    private IRenderedComponent<ChartSkills> RenderRiseFolder(Chart[] charts)
    {
        return RenderFolder(MixEnum.Rise, charts, Pass(charts[0], 965_000));
    }

    private IRenderedComponent<ChartSkills> RenderFolder(MixEnum mix, Chart[] charts, params RecordedPhoenixScore[] scores) =>
        RenderFolder(mix, charts, $"/TierLists/{charts[0].Type.Category()}/24?TierListType=Score", scores);

    private IRenderedComponent<ChartSkills> RenderFolder(MixEnum mix, Chart[] charts, string address, params RecordedPhoenixScore[] scores)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(_signedIn);
        if (_signedIn)
            CurrentUser.SetupGet(c => c.User)
                .Returns(new User(Me, "Tester", true, null, new Uri("https://piu.test/me.png"), null));
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Services.AddSingleton(Mock.Of<IRandomNumberGenerator>());

        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(scores);
        Mediator.Setup(m => m.Send(It.Is<GetPlayerStatsQuery>(q => q.UserId == Me && q.Mix == mix),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Me, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 24.6, 23.4, 24.6));
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        Mediator.Setup(m => m.Send(
                new GetBlendedTierListQuery(charts[0].Type, 24, "Score", false, null, mix),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(charts.Select((c, i) => i == 0
                ? new SongTierListEntry("Final", c.Id, TierListCategory.Hard, 100)
                : new SongTierListEntry("Final", c.Id, TierListCategory.Easy, -100)).ToArray(), false));
        Mediator.Setup(m => m.Send(new GetFolderCohortStatsQuery(mix, charts[0].Type, 24, 24.6, 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FolderCohortSummaryRecord(4, 1.5, .75));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartBadgePresenceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartBadgePresenceRecord>>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PeerStanding>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCrossMixPassesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        this.RenderInteractive();
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return RenderComponent<ChartSkills>();
    }

    private static RecordedPhoenixScore Pass(Chart chart, int score)
    {
        return new RecordedPhoenixScore(chart.Id, score, null, false, new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private static Chart RiseHalfDouble(string song)
    {
        return ChartOn(MixEnum.Rise, ChartType.HalfDouble, song);
    }

    private static Chart ChartOn(MixEnum mix, ChartType type, string song, Channel? channel = null)
    {
        return new Chart(Guid.NewGuid(), mix,
            new Song(song, SongType.Arcade, new Uri($"https://piu.test/{Uri.EscapeDataString(song)}.png"),
                TimeSpan.FromSeconds(125), "BanYa", Bpm.From(160, 160), channel),
            type, 24, mix, "SUNNY", 700);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task ChartDetailsGoesThroughTheChartsInViewTierByTierAndNotThoseOfAFoldedTier()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var cut = RenderFolder(MixEnum.Phoenix2, Songs("Conflict", "Digitalis", "Halcyon"));
        Assert.Equal(["Digitalis", "Halcyon", "Conflict"], cut.Handed());

        await cut.Find(".tier-section-header").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Conflict"], cut.Handed());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AScoreSavedInChartDetailsShowsAtOnceAndMovesItsCardOnlyOnceTheyAreClosed()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        UiSettings.Setup(s => s.GetSetting("TierLists__GroupBy", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("Score Ranking");
        var charts = Songs("Conflict", "Digitalis");
        var cut = RenderFolder(MixEnum.Phoenix2, charts, Pass(charts[0], 972_000));
        await cut.Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Conflict", "Digitalis"], cut.Handed());

        await cut.SaveInDetailsAsync(charts[1], 991_204);
        Assert.Contains("991,204", cut.FindAll(".tier-chart-card")[1].TextContent);
        Assert.Equal(2, cut.FindAll(".tier-section").Count);

        await cut.CloseDetailsAsync();
        Assert.Contains("No peer has passed it", Assert.Single(cut.FindAll(".tier-section-name")).TextContent);

        await cut.SaveInDetailsAsync(charts[0], 960_000, isBroken: true);
        Assert.Equal(2, cut.FindAll(".tier-section").Count);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AChartTakenOffToDoInChartDetailsLeavesTheFilteredListOnlyOnceTheyAreClosed()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var charts = Songs("Conflict", "Digitalis");
        UiSettings.Setup(s => s.GetSetting(FilterSettingsKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("{\"ToDo\":true}");
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(charts.Select(chart => new SavedChartRecord(ChartListType.ToDo, chart.Id)).ToArray());
        var cut = RenderFolder(MixEnum.Phoenix2, charts);
        await cut.Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        cut.Handed();

        await cut.ListedAsync(charts[0], ChartListType.ToDo, false);
        Assert.Equal(["Conflict", "Digitalis"], Listed(cut));

        await cut.CloseDetailsAsync();
        Assert.Equal(["Digitalis"], Listed(cut));
        Mediator.Verify(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Chart[] Songs(params string[] songs) => songs.Select(song => ChartOn(MixEnum.Phoenix2, ChartType.Double, song)).ToArray();
}
