using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardChallengesPageTests : ComponentTestBase
{
    private const string Path = "/Leaderboards/Challenges";

    private static readonly DateTimeOffset Now = new(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);

    private static readonly Chart HiBi = new(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Hi Bi", SongType.Arcade,
            new Uri("https://example.com/art.png"), TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), ChartType.Double, 22,
        MixEnum.Phoenix2, null, 900);

    private readonly User _viewer = Player("PlayerTwelve");
    private GetLeaderboardQuery? _asked;

    public LeaderboardChallengesPageTests()
    {
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddScoped<ShellContext>();
        Services.AddScoped<ChartCatalogCache>();
        ComponentFactories.AddStub<LeaderboardOpenRows>();
        SetRendererInfo(new RendererInfo("Static", false));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { HiBi });
        GivenThisWeek();
        GivenToday(isLimbo: false);
    }

    private static User Player(string name) => new(Guid.NewGuid(), Name.From(name), true, null,
        new Uri("https://example.com/p.png"), null);

    private static LeaderboardRow Row(int place, string name, double figure, PlayerFigures? figures = null)
    {
        return new LeaderboardRow(place, Player(name), PlayerVisibility.PublicOnly, figure, figures ?? new PlayerFigures());
    }

    private void SignIn()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(_viewer);
    }

    private static CountedEntry Entry(double value, bool isBroken = false) =>
        new(HiBi.Id, 950_000, PhoenixPlate.FairGame, isBroken, value);

    private void GivenThisWeek(params double[] values)
    {
        var lastWeek = new CountedWeek(new DateOnly(2026, 6, 29), false, 9, new[] { Entry(999) });
        var weeks = values.Length == 0
            ? new[] { lastWeek }
            : new[] { new CountedWeek(new DateOnly(2026, 7, 6), true, values.Length + 1, values.Select(v => Entry(v)).ToArray()), lastWeek };
        Mediator.Setup(m => m.Send(new GetCountedWeeksQuery(MixEnum.Phoenix2, _viewer.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(weeks);
    }

    private void GivenToday(bool isLimbo, double? played = null, TimeSpan? left = null)
    {
        Mediator.Setup(m => m.Send(new GetDailyStepQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(HiBi.Id, Now, isLimbo, Now + (left ?? new TimeSpan(17, 20, 30))));
        var days = new List<CountedDay> { new(new DateOnly(2026, 7, 11), false, Entry(888)) };
        if (played is { } value) days.Insert(0, new CountedDay(new DateOnly(2026, 7, 12), true, Entry(value, isBroken: value == 0)));
        Mediator.Setup(m => m.Send(new GetCountedDaysQuery(MixEnum.Phoenix2, _viewer.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(days);
    }

    private IRenderedComponent<Challenges> Open(string query = "", MixEnum mix = MixEnum.Phoenix2, LeaderboardFilter? filter = null,
        params LeaderboardRow[] rows)
    {
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .Callback<MediatR.IRequest<LeaderboardPage>, CancellationToken>((q, _) => _asked = (GetLeaderboardQuery)q)
            .ReturnsAsync(() => new LeaderboardPage(new LeaderboardsSummary(Now, 30), new[] { LeaderboardKind.Pumbility, _asked!.Board!.Value },
                _asked.Board.Value, filter ?? LeaderboardFilter.Everyone, rows, rows.Length, 1, 1, null, null, Array.Empty<Name>(),
                new BoardsSoFar(24, 130)));
        Services.GetRequiredService<NavigationManager>().NavigateTo(Path + query);
        return RenderComponent<Challenges>();
    }

    private static string[] Texts(IEnumerable<IElement> elements)
    {
        return elements.Select(e => string.Join(' ', e.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .ToArray();
    }

    private static string[] NowLine(IRenderedComponent<Challenges> cut) => Texts(cut.Find(".lb-now").Children);

    [Theory]
    [InlineData("", LeaderboardKind.WeeklyCharts, "Weekly Charts",
        "Your best 4 charts each week, added up. A fifth chart only counts if it beats one of them, so you don't have to play them all.")]
    [InlineData("?b=daily", LeaderboardKind.DailyStep, "Daily Step",
        "Every day's chart, added up. Limbo Days don't count, because a low pass wins those.")]
    [InlineData("?b=pumbility", LeaderboardKind.WeeklyCharts, "Weekly Charts",
        "Your best 4 charts each week, added up. A fifth chart only counts if it beats one of them, so you don't have to play them all.")]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-016")]
    [Trait("Verifies", "BOARDS-017")]
    public void TheTwoBoardsAreWeeklyChartsThenDailyStepEachUnderWhatItAddsUp(string query, LeaderboardKind board, string title,
        string line)
    {
        var cut = Open(query);

        Assert.Equal(board, _asked!.Board);
        Assert.Equal($"Phoenix 2 · {title}", cut.Find(".sbd-eyebrow").TextContent);
        Assert.Equal(line, cut.Find(".lb-say").TextContent.Trim());
        Assert.Equal(new[]
            {
                ("Weekly Charts", Path, board == LeaderboardKind.WeeklyCharts ? "true" : null),
                ("Daily Step", Path + "?b=daily", board == LeaderboardKind.DailyStep ? "true" : null)
            },
            cut.FindAll(".lb-seg a").Select(a => (a.TextContent.Trim(), a.GetAttribute("href")!, a.GetAttribute("aria-current"))));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-001")]
    public void ThePageWearsTheSectionsHeaderWithItsOwnNameFilled()
    {
        var cut = Open();

        Assert.Equal("PIU Scores Leaderboards", cut.Find("h4").TextContent);
        Assert.Equal(new[] { ("Overview", null), ("Leaderboards: Rankings", null), ("Weekly & Daily", "page"), ("By the Numbers", null), ("How It's Counted", null) },
            cut.FindAll(".olb-section-nav a").Select(a => (a.TextContent.Trim(), a.GetAttribute("aria-current"))));
        Assert.Equal("Weekly & Daily", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "BOARDS-001")]
    public void AnOlderMixGoesToRankings(MixEnum mix)
    {
        var cut = Open("?b=daily", mix);

        Assert.EndsWith("/Leaderboards/Rankings", Services.GetRequiredService<NavigationManager>().Uri);
        Assert.Empty(cut.Markup.Trim());
        Assert.Null(_asked);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "BOARDS-006")]
    public void AWeeklyRowShowsTheWeeksTheBestOneAndTheSum()
    {
        var cut = Open(rows: Row(1, "PlayerNineteen", 20_374.6, new PlayerFigures { WeeksCounted = 17, BestWeek = 1_421.5 }));

        Assert.Equal(new[] { "#", "Player", "Leaderboards: Weeks", "Best week", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
        Assert.Equal(new[] { "Leaderboards: 17 of 24", "1,422", "20,375" }, Texts(cut.Find(".olb-grid-row").Children.Skip(2).SkipLast(1)));
        Assert.Equal(new[] { "olb-hide-phone", "olb-hide-narrow", "" }, cut.Find(".olb-grid-head").Children.Skip(2).SkipLast(1)
            .Select(c => c.ClassList.FirstOrDefault(name => name.StartsWith("olb-hide-")) ?? ""));
        Assert.Equal("Leaderboards: Weeks", cut.Find("[data-open-row]").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "BOARDS-006")]
    public void ADailyRowShowsTheDaysTheAverageAndTheSum()
    {
        var cut = Open("?b=daily", rows: Row(1, "PlayerTwentyOne", 37_440.2, new PlayerFigures { DaysCounted = 108, DailyStepAverage = 346.67 }));

        Assert.Equal(new[] { "#", "Player", "Days", "Leaderboards: Average", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
        Assert.Equal(new[] { "Leaderboards: 108 of 130", "347", "37,440" }, Texts(cut.Find(".olb-grid-row").Children.Skip(2).SkipLast(1)));
        Assert.Equal(new[] { "olb-hide-phone", "olb-hide-narrow", "" }, cut.Find(".olb-grid-head").Children.Skip(2).SkipLast(1)
            .Select(c => c.ClassList.FirstOrDefault(name => name.StartsWith("olb-hide-")) ?? ""));
        Assert.Equal("Days", cut.Find("[data-open-row]").GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(new double[0], "This week: Leaderboards: 0 of 4 counted")]
    [InlineData(new[] { 340.1 }, "This week: Leaderboards: 1 of 4 counted · 340.10")]
    [InlineData(new[] { 340.1, 335, 331.2 }, "This week: Leaderboards: 3 of 4 counted · 1,006.30")]
    [InlineData(new[] { 340.1, 335, 331.2, 328.4 }, "This week: Leaderboards: 4 of 4 counted · 1,334.70 · beat 328.40 to add more")]
    [Trait("Verifies", "BOARDS-018")]
    public void ThisWeekSaysHowManyCountAndWhatToBeat(double[] values, string expected)
    {
        SignIn();
        GivenThisWeek(values);

        var cut = Open("?who=rivals", filter: new LeaderboardFilter(LeaderboardCrowd.Rivals));

        Assert.Equal(new[] { expected, "rotates Monday midnight ET", "Play this week →" }, NowLine(cut));
        Assert.Equal("/WeeklyCharts", cut.Find(".lb-now a").GetAttribute("href"));
        Assert.Equal($"Leaderboards: {values.Length} of 4", cut.Find(".lb-now b").TextContent);
    }

    [Theory]
    [InlineData(null, "Today: Hi Bi D22 · you haven't played it")]
    [InlineData(346.8, "Today: Hi Bi D22 · 346.80")]
    [InlineData(0.0, "Today: Hi Bi D22 · 0.00")]
    [Trait("Verifies", "BOARDS-018")]
    public void TodaySaysWhatTheChartIsAndWhatYouHaveOnIt(double? played, string expected)
    {
        SignIn();
        GivenToday(isLimbo: false, played);

        var cut = Open("?b=daily");

        Assert.Equal(new[] { expected, "resets in 17h 20m", "Today's board →" }, NowLine(cut));
        Assert.Equal("/WeeklyCharts", cut.Find(".lb-now a").GetAttribute("href"));
        Assert.Equal("Play today's chart and you'll be on this board.", cut.Find(".cld-standing").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-018")]
    [Trait("Verifies", "BOARDS-009")]
    public void OnALimboDayTheLineSaysItDoesntCountAndNobodyIsToldToPlay()
    {
        SignIn();
        GivenToday(isLimbo: true, played: 310);

        var cut = Open("?b=daily");

        Assert.Equal(new[] { "Today is Limbo Day, so it doesn't count here.", "resets in 17h 20m", "Today's board →" }, NowLine(cut));
        Assert.Equal("You're not on this board yet.", cut.Find(".cld-standing").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-009")]
    public void AViewerWithNoWeekIsToldToPlayOne()
    {
        SignIn();

        Assert.Equal("Play one of this week's charts and you'll be on this board.",
            Open().Find(".cld-standing").TextContent.Trim());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?b=daily")]
    [Trait("Verifies", "BOARDS-018")]
    [Trait("Verifies", "BOARDS-009")]
    public void AVisitorReadsTheBoardAndNothingAboutThemselves(string query)
    {
        var cut = Open(query, rows: Row(1, "PlayerNineteen", 900));

        Assert.Empty(cut.FindAll(".lb-now"));
        Assert.Empty(cut.FindAll(".cld-standing"));
        Assert.Single(cut.FindAll(".olb-grid-row"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-018")]
    public void WithNoBoardDrawnTodayThereIsNoLine()
    {
        SignIn();
        Mediator.Setup(m => m.Send(new GetDailyStepQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyStepBoard?)null);

        Assert.Empty(Open("?b=daily").FindAll(".lb-now"));
    }
}
