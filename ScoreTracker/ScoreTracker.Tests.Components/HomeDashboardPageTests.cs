using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Moq;
using MudBlazor;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.HomePage.Contracts.Commands;
using ScoreTracker.HomePage.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services.HomeDashboard;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class HomeDashboardPageTests : ComponentTestBase
{
    public HomeDashboardPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(Guid.NewGuid(), "Me", true, null, new Uri("https://piu.test/me.png"), null));
        UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(nameof(ChartDetailsDialog.DetailsTab.History));
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        Services.AddSingleton(Options.Create(new DevAuthConfiguration()));
        Services.AddSingleton(Mock.Of<IUiNotificationHub>());
        Services.AddSingleton(Mock.Of<IUserReader>());
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddScoped<ChartCatalogCache>();
        Services.AddScoped<CommunityGlowReader>();
        this.RenderInteractive();
    }

    private static HomePageWidgetRecord SuggestedCharts(MixEnum? pinned) =>
        Widget("suggested-charts", new SuggestedChartsConfig { Goal = SuggestedGoal.ScorePush, Mix = pinned });

    private static HomePageWidgetRecord WeeklyCharts(MixEnum? pinned) =>
        Widget("weekly-challenge", new WeeklyConfig { Mode = WeeklyBoardMode.All, Mix = pinned });

    private static HomePageWidgetRecord Widget<T>(string type, T config) =>
        new(Guid.NewGuid(), type, null, 0, "1x2", WidgetConfigJson.Write(config), 1);

    private void GivenAPageOnPhoenix2Holding(params HomePageWidgetRecord[] widgets)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMyHomePagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new HomePageRecord(Guid.NewGuid(), "Home", 0, true, MixEnum.Phoenix2,
                    widgets.Select((w, i) => w with { Ordinal = i }).ToArray())
            });
    }

    private Guid GivenOneChart(ChartType type, params MixEnum[] mixes)
    {
        var id = Guid.NewGuid();
        var song = new Song("Achluoias", SongType.Arcade, new Uri("https://piu.test/art.png"),
            TimeSpan.FromMinutes(2), "Artist", null);
        foreach (var mix in mixes)
        {
            Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new Chart(id, mixes[0], song, type, 20, mix, null, 1200) });
            Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RecordedPhoenixScore(id, 991_500, null, false, DateTimeOffset.UnixEpoch));
        }

        Mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartRecommendation(RecommendationCategories.PushPGs, id, string.Empty) });
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(id, DateTimeOffset.MaxValue) });
        return id;
    }

    private IRenderedFragment RenderPage() => Render(builder =>
    {
        builder.OpenComponent<MudDialogProvider>(0);
        builder.CloseComponent();
        builder.OpenComponent<MudPopoverProvider>(1);
        builder.CloseComponent();
        builder.OpenComponent<HomeDashboard>(2);
        builder.CloseComponent();
    });

    private const string SaveButton = ".chart-details-record .qr-save-btn";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static async Task SaveAScoreFromTheChartOf(IRenderedFragment page, int widget)
    {
        page.WaitForState(() => page.FindAll(".dash-target-row").Count > widget, Patience);
        await page.InvokeAsync(() => page.FindAll(".dash-target-row")[widget].ClickAsync(new MouseEventArgs()));
        page.WaitForState(() => page.FindAll(SaveButton).Count > 0, Patience);
        await page.InvokeAsync(() => page.Find(SaveButton).ClickAsync(new MouseEventArgs()));
    }

    private static async Task CloseTheDetails(IRenderedFragment page)
    {
        await page.InvokeAsync(() =>
            page.FindAll("button").Single(b => b.TextContent.Trim() == "Close").ClickAsync(new MouseEventArgs()));
        page.WaitForState(() => page.FindAll(SaveButton).Count == 0, Patience);
    }

    private MixEnum[] MixesSavedTo(Guid chartId) => Mediator.Invocations
        .Select(i => i.Arguments[0]).OfType<UpdatePhoenixBestAttemptCommand>()
        .Where(c => c.ChartId == chartId).Select(c => c.Mix).ToArray();

    [Theory]
    [InlineData(true, "http://localhost/", 1)]
    [InlineData(false, "http://localhost/Login", 0)]
    [Trait("Verifies", "HOME-001")]
    public void APlayerSeesTheirOwnPageAndAnybodyElseIsSentToSignIn(bool isSignedIn, string endsAt, int pages)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isSignedIn);
        GivenAPageOnPhoenix2Holding();

        var page = RenderPage();

        Assert.Equal(endsAt, Services.GetRequiredService<FakeNavigationManager>().Uri);
        Assert.Equal(pages, page.FindAll(".dash-pagetab.active").Count);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-002")]
    [Trait("Verifies", "HOME-006")]
    public async Task AHalfDoubleOpenedFromAWidgetPinnedToRiseShowsItsDetailsOnRise()
    {
        var halfDouble = GivenOneChart(ChartType.HalfDouble, MixEnum.Rise);
        GivenAPageOnPhoenix2Holding(SuggestedCharts(MixEnum.Rise));
        var page = RenderPage();

        await SaveAScoreFromTheChartOf(page, widget: 0);

        Assert.Equal(new[] { MixEnum.Rise }, MixesSavedTo(halfDouble));
        Assert.Equal(MixEnum.Rise, page.FindComponent<ChartDetailsDialog>().Instance.Mix);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-002")]
    [Trait("Verifies", "HOME-006")]
    [Trait("Verifies", "COMPWID-002")]
    public async Task AChartBothMixesHoldOpensOnTheMixOfTheWidgetItIsOpenedFrom()
    {
        var shared = GivenOneChart(ChartType.Double, MixEnum.Phoenix2, MixEnum.RiseArcade);
        GivenAPageOnPhoenix2Holding(WeeklyCharts(MixEnum.RiseArcade), WeeklyCharts(null));
        var page = RenderPage();

        await SaveAScoreFromTheChartOf(page, widget: 0);
        await CloseTheDetails(page);
        await SaveAScoreFromTheChartOf(page, widget: 1);

        Assert.Equal(new[] { MixEnum.RiseArcade, MixEnum.Phoenix2 }, MixesSavedTo(shared));
        Assert.Equal(MixEnum.Phoenix2, page.FindComponent<ChartDetailsDialog>().Instance.Mix);
    }

    private readonly List<Guid> _marks = new();
    private int _hands;

    private static HomePageWidgetRecord ToDo(string size) =>
        Widget("suggested-charts", new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo }) with { SizePreset = size };

    private Chart[] GivenChartsOnPhoenix2(int count, int marked, int handSize = 12)
    {
        var charts = Enumerable.Range(0, count).Select(i => new Chart(Guid.NewGuid(), MixEnum.Phoenix2,
            new Song($"Song {i:00}", SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2),
                "Artist", null), ChartType.Single, 20, MixEnum.Phoenix2, null, 1200)).ToArray();
        _marks.AddRange(charts.Take(marked).Select(c => c.Id));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _marks.Select(id => new SavedChartRecord(ChartListType.ToDo, id)).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest c, CancellationToken _) => _marks.Add(((SaveChartToListCommand)c).ChartId))
            .Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest c, CancellationToken _) => _marks.Remove(((RemoveChartFromListCommand)c).ChartId))
            .Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var hand = _marks.Count > handSize ? _marks.Skip(_hands).Take(handSize) : _marks;
                _hands++;
                return hand.Select(id => new ChartRecommendation(RecommendationCategories.ToDo, id, string.Empty,
                    DrawnFromMore: _marks.Count > handSize)).ToArray();
            });
        return charts;
    }

    private static string[] Listed(IRenderedFragment page, string names = ".dash-target-name") =>
        page.FindAll(names).Select(n => n.TextContent.Trim()).ToArray();

    private static Task PressTheBookmark(IRenderedFragment page) =>
        page.Find(".chart-details-title button[aria-label='To Do']").ClickAsync(new MouseEventArgs());

    [Theory]
    [InlineData("1x2", ".dash-target-row", ".dash-target-name")]
    [InlineData("4x1", ".dash-chart-card", ".dash-card-name")]
    [Trait("Verifies", "SUGGEST-026")]
    public async Task TakingTheBookmarkOffLeavesTheOtherElevenAndPuttingItBackReturnsItsRow(string size, string row,
        string name)
    {
        var charts = GivenChartsOnPhoenix2(count: 40, marked: 40);
        GivenAPageOnPhoenix2Holding(ToDo(size));
        var page = RenderPage();
        var hand = Listed(page, name);
        Assert.Equal(12, hand.Length);

        await page.FindAll(row)[3].ClickAsync(new MouseEventArgs());
        await PressTheBookmark(page);

        Assert.DoesNotContain(charts[3].Id, _marks);
        Assert.Equal(hand.Where(n => n != hand[3]), Listed(page, name));
        Assert.True(page.FindComponent<ChartDetailsDialog>().Instance is { Visible: true, IsToDo: false });

        await PressTheBookmark(page);

        Assert.Contains(charts[3].Id, _marks);
        Assert.Equal(hand, Listed(page, name));
        Assert.Equal(1, _hands);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-026")]
    public async Task AChartMarkedFromAnotherWidgetsDetailsJoinsTheListAndTheOtherWidgetIsLeftAlone()
    {
        var charts = GivenChartsOnPhoenix2(count: 3, marked: 2);
        Mediator.Setup(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                !q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartRecommendation(RecommendationCategories.PushPGs, charts[2].Id, string.Empty) });
        GivenAPageOnPhoenix2Holding(SuggestedCharts(null), ToDo("1x2"));
        var page = RenderPage();
        Assert.Equal(new[] { "Song 02", "Song 00", "Song 01" }, Listed(page));

        await page.FindAll(".dash-target-row")[0].ClickAsync(new MouseEventArgs());
        await PressTheBookmark(page);

        Assert.Equal(new[] { "Song 02", "Song 00", "Song 01", "Song 02" }, Listed(page));
        Mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
            !q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>()), Times.Once);

        await PressTheBookmark(page);

        Assert.Equal(new[] { "Song 02", "Song 00", "Song 01" }, Listed(page));
        Assert.Equal(2, _hands);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-026")]
    public async Task AChartUnmarkedBeforeThePickItsMarkStartedIsDoneNeverShows()
    {
        var charts = GivenChartsOnPhoenix2(count: 3, marked: 2);
        Mediator.Setup(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                !q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartRecommendation(RecommendationCategories.PushPGs, charts[2].Id, string.Empty) });
        GivenAPageOnPhoenix2Holding(SuggestedCharts(null), ToDo("1x2"));
        var page = RenderPage();
        var pick = new TaskCompletionSource<IEnumerable<ChartRecommendation>>();
        Mediator.Setup(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
            q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>())).Returns(pick.Task);

        await page.FindAll(".dash-target-row")[0].ClickAsync(new MouseEventArgs());
        await PressTheBookmark(page);
        await PressTheBookmark(page);
        pick.SetResult(charts.Select(c =>
            new ChartRecommendation(RecommendationCategories.ToDo, c.Id, string.Empty)).ToArray());

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".dash-stale")));
        Assert.Equal(new[] { "Song 02", "Song 00", "Song 01" }, Listed(page));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-026")]
    public async Task AMarkMadeOnOnePageDealsNoSecondHandOnTheNext()
    {
        var charts = GivenChartsOnPhoenix2(count: 4, marked: 3, handSize: 1);
        Mediator.Setup(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                !q.Categories!.Contains(RecommendationCategory.ToDo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ChartRecommendation(RecommendationCategories.PushPGs, charts[3].Id, string.Empty) });
        Mediator.Setup(m => m.Send(It.IsAny<GetMyHomePagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new HomePageRecord(Guid.NewGuid(), "Push", 0, true, MixEnum.Phoenix2, new[] { SuggestedCharts(null) }),
                new HomePageRecord(Guid.NewGuid(), "Plan", 1, false, MixEnum.Phoenix2, new[] { ToDo("1x2") })
            });
        var page = RenderPage();
        await page.Find(".dash-target-row").ClickAsync(new MouseEventArgs());
        await PressTheBookmark(page);

        await page.FindAll(".dash-pagetab").Single(t => t.TextContent.Trim() == "Plan").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { "Song 00" }, Listed(page));
        await page.Find(".dash-target-row").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "Song 00" }, Listed(page));
        Assert.Equal(1, _hands);
    }

    [Theory]
    [InlineData(1, "Nothing here yet.", 1)]
    [InlineData(3, "Song 02", 2)]
    [Trait("Verifies", "SUGGEST-023")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task TakingOffTheLastRowSaysNothingIsLeftOnlyWhenNothingIs(int marked, string left, int hands)
    {
        GivenChartsOnPhoenix2(count: 3, marked: marked, handSize: 1);
        GivenAPageOnPhoenix2Holding(ToDo("1x2"));
        var page = RenderPage();
        Assert.Equal(new[] { "Song 00" }, Listed(page));

        await page.Find(".dash-target-row").ClickAsync(new MouseEventArgs());
        await PressTheBookmark(page);

        Assert.Contains(left, page.Find(".dash-widget-body").TextContent);
        Assert.Equal(hands, _hands);
    }

    [Fact]
    [Trait("Verifies", "HOME-011")]
    public async Task AWidgetThatWasDraggedTradesPlacesOrGoesToTheEnd()
    {
        var (first, second) = (SuggestedCharts(null), WeeklyCharts(null));
        GivenAPageOnPhoenix2Holding(first, second);
        var page = RenderPage();
        await page.Find("button[title='Edit']").ClickAsync(new MouseEventArgs());
        page.HasWhatItsScriptLooksFor($".dash-cell[data-widget-id='{first.Id}'] .dash-drag-handle", $".dash-cell[data-widget-id='{second.Id}'] .dash-drag-handle");
        var dashboard = page.FindComponent<HomeDashboard>();
        Assert.Same(dashboard.Instance, ((Microsoft.JSInterop.DotNetObjectReference<HomeDashboard>)Assert.Single(JSInterop.Invocations["dashboardGrid.init"]).Arguments[1]!).Value);

        await page.InvokeAsync(() => dashboard.Instance.OnWidgetSwapped($"{first.Id}", $"{second.Id}"));
        await page.InvokeAsync(() => dashboard.Instance.OnWidgetMovedToEnd($"{first.Id}"));

        Mediator.Verify(m => m.Send(new SwapHomePageWidgetsCommand(first.Id, second.Id), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new MoveHomePageWidgetCommand(first.Id, int.MaxValue), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HOME-008")]
    public async Task EveryTextOfTheAddWidgetsPanelIsReadFromThePagesLanguage()
    {
        Mock.Get(Services.GetRequiredService<IStringLocalizer<App>>()).Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, $"<{key}>"));
        GivenAPageOnPhoenix2Holding();
        var page = RenderPage();
        await page.Find("button[title='<Edit>']").ClickAsync(new MouseEventArgs());
        await page.FindAll("button").First(b => b.TextContent.Trim() == "<Add Widgets>").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "<Progress>", "<Compete>", "<Play>", "<Utility>" },
            Listed(page, ".dash-drawer-body .mud-typography-overline"));
        Assert.All(Listed(page, ".dash-drawer-body .mud-typography"), text => Assert.Matches("^<.+>$", text));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "HOME-009")]
    [Trait("Verifies", "SUGGEST-001")]
    public async Task AddWidgetsOffersToDoBesideTheOtherSuggestedChartsCardsAndTheWidgetItAddsIsTitledToDo(MixEnum mix)
    {
        var held = new List<HomePageWidgetRecord> { WeeklyCharts(null) };
        Mediator.Setup(m => m.Send(It.IsAny<GetMyHomePagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { new HomePageRecord(Guid.NewGuid(), "Home", 0, true, mix, held.ToArray()) });
        Mediator.Setup(m => m.Send(It.IsAny<AddHomePageWidgetCommand>(), It.IsAny<CancellationToken>()))
            .Callback((IRequest<HomePageWidgetRecord> c, CancellationToken _) =>
            {
                var added = (AddHomePageWidgetCommand)c;
                held.Add(new HomePageWidgetRecord(Guid.NewGuid(), added.WidgetType, added.Title, 1, added.SizePreset,
                    added.ConfigJson, added.ConfigVersion));
            })
            .ReturnsAsync(() => held[^1]);
        var page = RenderPage();
        await page.Find("button[title='Edit']").ClickAsync(new MouseEventArgs());
        await page.FindAll("button").Single(b => b.TextContent.Trim() == "Add Widgets").ClickAsync(new MouseEventArgs());

        var cards = page.FindAll(".dash-drawer-item").Where(c => c.TextContent.Contains("Suggested ·")
                                                                 || c.TextContent.Contains("To Do")).ToArray();
        Assert.Equal(new[]
        {
            "Suggested · Title Hunt", "Suggested · Score Push", "Suggested · Fill Gaps", "Suggested · Pumbility Push",
            "Suggested · Hot Streak", "To Do"
        }, cards.Select(c => c.QuerySelector("p")!.TextContent.Trim()));
        Assert.Contains("Charts from your To Do list.", cards[^1].TextContent);

        await cards[^1].ClickAsync(new MouseEventArgs());

        Assert.Equal(("suggested-charts", "1x2"), (held[^1].WidgetType, held[^1].SizePreset));
        Assert.Equal(WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo }), held[^1].ConfigJson);
        Assert.Equal("To Do", page.FindAll(".dash-widget-title").Last().TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AScoreSavedInChartDetailsStandsOnTheSuggestionOfItsMixAndABookmarkLeadsToTheList()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var id = GivenOneChart(ChartType.Single, MixEnum.Phoenix2, MixEnum.Phoenix);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new RecordedPhoenixScore(id, 955_000, null, false, DateTimeOffset.UnixEpoch)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        GivenAPageOnPhoenix2Holding(SuggestedCharts(null), SuggestedCharts(MixEnum.Phoenix));
        var page = RenderPage();
        Assert.Equal(2, page.FindAll(".dash-target-row").Count(row => row.TextContent.Contains("955,000")));
        await page.Find(".dash-target-row").ClickAsync(new MouseEventArgs());
        var chart = page.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance.Parameters.Get(d => d.Chart)!;

        await page.SaveInDetailsAsync(chart, 991_204);
        await page.ListedAsync(chart, ChartListType.ToDo, true);

        Assert.Equal([true, false], page.FindAll(".dash-target-row").Select(row => row.TextContent.Contains("991,204")));
        Assert.True(page.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance.Parameters.Get(d => d.IsToDo));
        Mediator.Verify(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
