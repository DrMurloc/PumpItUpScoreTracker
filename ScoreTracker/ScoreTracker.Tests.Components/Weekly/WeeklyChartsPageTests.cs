using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components.Challenges;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.Web.Pages.Competition;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class WeeklyChartsPageTests : ComponentTestBase
{
    private static readonly DateTimeOffset LastRotation = new(2026, 7, 6, 5, 0, 0, TimeSpan.Zero);

    private readonly Chart _chart = WeekOf.Chart(ChartType.Single, 21, "Hi Bi");

    public WeeklyChartsPageTests()
    {
        ComponentFactories.AddStub<ChallengeDialogHost>();
        ComponentFactories.AddStub<NotYetFeatured>();
        ComponentFactories.AddStub<RecordAScore>();
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddScoped<ShellContext>().AddScoped<ChartCatalogCache>().AddScoped<CommunityGlowReader>();
        SetRendererInfo(new RendererInfo("Static", false));
        MixIs(MixEnum.Phoenix2);
        Answer<GetChartsQuery, IEnumerable<Chart>>([_chart]);
        Answer<GetPastWeeklyDatesQuery, IEnumerable<DateTimeOffset>>([LastRotation]);
        Answer<GetAlreadyPlayedWeeklyChartsQuery, IEnumerable<Guid>>([]);
        Answer<GetWeeklyBoardQuery, WeeklyBoardView>(new WeeklyBoardView([new WeeklyBoardChartSummary(_chart.Id, WeekOf.End, 0, [], null, false, [], 0)], true, false));
        Answer<GetMonthlyLeaderboardQuery, MonthlyLeaderboardView>(new MonthlyLeaderboardView([], 1, 4, null, null));
        Answer<GetUserDailyStepHistoryQuery, IEnumerable<DailyStepHistoryRecord>>([]);
        Answer<GetMyCommunitiesQuery, IEnumerable<CommunityOverviewRecord>>([]);
        Answer<GetMyRivalsQuery, IReadOnlyList<RivalSubject>>([]);
        Answer<GetWeekQuery, WeekView>(WeekOf.Boards(new WeekBoard(_chart, [WeekOf.Row(1, WeekOf.Player("PlayerOne", country: "Brazil"), 990_000)])));
        Answer<GetCountryImagesQuery, IReadOnlyDictionary<Name, Uri>>(new Dictionary<Name, Uri>());
    }

    [Theory]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.Live, false, true)]
    public void TheToggleAloneChoosesBetweenTheTwoPages(FeatureState state, bool isOwner, bool isNew)
    {
        Toggles.Set(FeatureToggle.OpenBoard, state);
        if (isOwner) SignIn(Owner);

        ExpectTheNewPage(Open(), isNew);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData("?week=2026-07-06")]
    [InlineData("?pool=1")]
    [InlineData("?chart=daily")]
    [InlineData("?type=CoOp")]
    public void EveryAddressPeopleHaveOpensTheNewPageAndWithTheToggleOffTodays(string query)
    {
        ExpectTheNewPage(Open(query), false);

        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);

        ExpectTheNewPage(Open(query), true);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-012")]
    [InlineData("?week=2026-07-06", "2026-07-06")]
    [InlineData("?week=2026-07-06T05:00:00Z&chart=s21", "2026-07-06")]
    [InlineData("?week=nonsense", null)]
    [InlineData("?week=", null)]
    public void TheWeekInTheAddressIsTheOneAskedFor(string query, string? week)
    {
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);

        Open(query);

        Assert.Equal(new GetWeekQuery(MixEnum.Phoenix2, null, week == null ? null : DateOnly.Parse(week, CultureInfo.InvariantCulture)), Mediator.Invocations.Select(asked => asked.Arguments[0]).OfType<GetWeekQuery>().Single());
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.Live)]
    public void AMixWithoutABoardSaysSoOnBoth(FeatureState state)
    {
        Toggles.Set(FeatureToggle.OpenBoard, state);
        MixIs(MixEnum.XX);

        var page = Open();

        Assert.Contains("Boards run per mix, and this one doesn't have its own rotation yet.", page.Markup);
        Assert.Empty(page.FindAll(".wk-page"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    public void SearchEnginesGetTheSameListFromBothPages()
    {
        var before = ListOf(Open());
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);

        Assert.Equal(before, ListOf(Open()));
        Assert.Contains("Hi Bi", before);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-003")]
    [Trait("Verifies", "WEEKPAGE-009")]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.Live)]
    public void OfAFinishedWeekSearchEnginesGetItsOwnChartsOnBoth(FeatureState state)
    {
        Toggles.Set(FeatureToggle.OpenBoard, state);
        var then = WeekOf.Chart(ChartType.Double, 20, "Bee");
        Answer<GetChartsQuery, IEnumerable<Chart>>([_chart, then]);
        Mediator.Setup(m => m.Send(It.Is<GetWeeklyBoardQuery>(asked => asked.WeekStart == LastRotation), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WeeklyBoardView([new WeeklyBoardChartSummary(then.Id, LastRotation, 0, [], null, false, [], 0)], false, false));
        Mediator.Setup(m => m.Send(It.Is<GetWeekQuery>(asked => asked.Week == DateOnly.FromDateTime(LastRotation.UtcDateTime)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WeekOf.Boards(new WeekBoard(then, [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 990_000)])) with { FinishedOn = LastRotation });

        var list = ListOf(Open($"?week={LastRotation:yyyy-MM-dd}"));

        Assert.Contains("Bee", list);
        Assert.DoesNotContain("Hi Bi", list);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "HMLIST-011")]
    [InlineData(null, "rare", "held")]
    [InlineData("true", null, null)]
    public void InTheDecksAHardmodeChartGlowsRedAndAMostHeldOneMintUnlessTheReaderSwitchedItOff(string? switchedOff, string? hardmode, string? mostHeld)
    {
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);
        SignIn(WeekOf.Player("PlayerSeven"));
        UiSettings.Setup(s => s.GetSetting(DifficultyGlow.SettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(switchedOff);
        var (d20, daily) = (WeekOf.Chart(ChartType.Double, 20), WeekOf.Chart(ChartType.Single, 17));
        Answer<GetWeekQuery, WeekView>(WeekOf.Boards(new WeekBoard(_chart, []), new WeekBoard(d20, [])) with { Daily = WeekOf.Daily(new WeekBoard(daily, [])) });
        HardmodeReader.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([Listed(_chart)]);
        HardmodeReader.Setup(h => h.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([Listed(d20)]);

        var page = Open();

        foreach (var deck in new[] { ".wk-side", "#wk-all", ".wk-bar" })
            Assert.Equal([hardmode, mostHeld, null], page.FindAll($"{deck} .piu-deck img.piu-bubble").Select(bubble => bubble.GetAttribute("data-glow")));

        static HardmodeChartEntry Listed(Chart chart) => new(chart.Id, chart.Type, chart.Level, 0, 0, 0, 0);
    }

    [Fact]
    public void TheNewPageAsksOneQuestionAndForTheFlagsOfWhoIsOnIt()
    {
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);
        SignIn(WeekOf.Player("PlayerSeven", country: "Peru"));

        Open("?chart=s21");

        Assert.Equal(new object[] { new GetWeekQuery(MixEnum.Phoenix2, CurrentUser.Object.User.Id, Country: "Peru") }, Mediator.Invocations.Select(asked => asked.Arguments[0]).Where(asked => asked is not GetCountryImagesQuery));
        Assert.Equal(new Name[] { "Brazil", "Peru" }, Mediator.Invocations.Select(asked => asked.Arguments[0]).OfType<GetCountryImagesQuery>().Single().Countries);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData("?who=rivals", "Rivals")]
    [InlineData("?community=example%20crew&chart=s21", "Example Crew")]
    [InlineData("?community=Second Crew", "Everyone")]
    public void TheAddressOfAGroupReachesThePage(string query, string picked)
    {
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);
        var (me, friend) = (WeekOf.Player("PlayerSeven"), WeekOf.Player("PlayerSix"));
        SignIn(me);
        Answer<GetWeekQuery, WeekView>(WeekOf.InGroups(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, friend, 990_000)])), me,
            (WeekCrowd.Rivals, null, [friend]), (WeekCrowd.Community, "Example Crew", [friend])));

        Assert.Equal(picked, Open(query).Find(".wk-who [aria-current]").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    public void TheAddressOfTheMonthReachesThePageAndTheFlagsOfItsPlayersAreAskedForWithTheOthers()
    {
        Toggles.Set(FeatureToggle.OpenBoard, FeatureState.Live);
        var chart = WeekOf.Chart(ChartType.Single, 21);
        Answer<GetWeekQuery, WeekView>(WeekOf.Boards(new WeekBoard(chart, [WeekOf.Row(1, WeekOf.Player("PlayerSix", country: "Peru"), 990_000)])) with
        {
            Month = WeekOf.Month(4, [chart], doubles: [WeekOf.Standing(1, WeekOf.Player("PlayerOne", country: "Chile"), 20, (chart, 980_000, 330))])
        });

        Assert.Equal("Doubles", Open("?tab=month&type=Double").Find(".wk-month > [data-board]:not([hidden]) h2").TextContent);
        Assert.Equal(new Name[] { "Chile", "Peru" }, Mediator.Invocations.Select(asked => asked.Arguments[0]).OfType<GetCountryImagesQuery>().Single().Countries.Order());
    }

    private static void ExpectTheNewPage(IRenderedFragment page, bool isNew)
    {
        Assert.Equal(isNew ? 1 : 0, page.FindAll(".wk-page").Count);
        Assert.Equal(isNew ? 0 : 1, page.FindAll(".challenge-head").Count);
        Assert.Equal(isNew ? 1 : 0, page.FindAll("script[src*=weekly-charts]").Count);
    }

    private static string ListOf(IRenderedFragment page) => page.Find("script[type='application/ld+json']").TextContent;

    private IRenderedComponent<WeeklyCharts> Open(string query = "")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/WeeklyCharts{query}");
        return RenderComponent<WeeklyCharts>();
    }

    private void SignIn(User user)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(user);
    }

    private void MixIs(MixEnum mix) => UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

    private void Answer<TQuestion, TAnswer>(TAnswer answer) where TQuestion : MediatR.IRequest<TAnswer>
    {
        Mediator.Setup(m => m.Send(It.IsAny<TQuestion>(), It.IsAny<CancellationToken>())).ReturnsAsync(answer);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData(FeatureState.Live)]
    [InlineData(FeatureState.Dark)]
    public void ChartDetailsAreHandedTheWeeksChartsInTheirOrder(FeatureState openBoard)
    {
        Toggles.Set(FeatureToggle.OpenBoard, openBoard);
        var (d20, daily) = (WeekOf.Chart(ChartType.Double, 20), WeekOf.Chart(ChartType.Single, 17));
        Answer<GetWeekQuery, WeekView>(WeekOf.Boards(new WeekBoard(d20, []), new WeekBoard(_chart, [])) with { Daily = WeekOf.Daily(new WeekBoard(daily, [])) });
        Answer<GetChartsQuery, IEnumerable<Chart>>([_chart, d20]);
        Answer<GetWeeklyBoardQuery, WeeklyBoardView>(new WeeklyBoardView([.. new[] { d20, _chart }.Select(chart => new WeeklyBoardChartSummary(chart.Id, WeekOf.End, 0, [], null, false, [], 0))], true, false));

        Assert.Equal([d20.Id, _chart.Id], Open().FindComponent<Bunit.TestDoubles.Stub<ChallengeDialogHost>>().Instance.Parameters.Get(host => host.Week));
    }
}
