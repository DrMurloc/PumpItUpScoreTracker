using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using MudBlazor;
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
}
