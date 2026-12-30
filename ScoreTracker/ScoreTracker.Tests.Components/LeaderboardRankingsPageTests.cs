using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using ScoreTracker.Web.Services.Theming;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardRankingsPageTests : ComponentTestBase
{
    private const string Path = "/Leaderboards/Rankings";

    private static readonly DateTimeOffset ReadAt = new(2026, 12, 22, 16, 40, 0, TimeSpan.Zero);

    private static readonly LeaderboardKind[] WithPumbility =
    {
        LeaderboardKind.Pumbility, LeaderboardKind.SinglesPumbility, LeaderboardKind.DoublesPumbility,
        LeaderboardKind.Completion
    };

    private static readonly LeaderboardKind[] OnPhoenix2 = WithPumbility.Concat(new[]
    {
        LeaderboardKind.Hardmode, LeaderboardKind.SinglesHardmode, LeaderboardKind.DoublesHardmode, LeaderboardKind.CoOp
    }).ToArray();

    private readonly User _viewer = Player("PlayerTwelve", "Chile");
    private GetLeaderboardQuery? _asked;

    public LeaderboardRankingsPageTests()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetCountryImage(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Uri("https://example.com/chile.png"));
        Services.AddSingleton(users.Object);
        Services.AddScoped<ShellContext>();
        Services.AddScoped<CommunityGlowReader>();
        ComponentFactories.AddStub<LeaderboardOpenRows>();
        SetRendererInfo(new RendererInfo("Static", false));
    }

    private static User Player(string name, string? country = null) => new(Guid.NewGuid(), Name.From(name), true, null,
        new Uri("https://example.com/p.png"), country == null ? null : (Name?)Name.From(country));

    private static LeaderboardRow Row(int place, string name, double figure, PlayerFigures? figures = null,
        bool isYou = false, bool isRival = false, bool isClubmate = false, User? player = null, int? onMonday = null)
    {
        return new LeaderboardRow(place, player ?? Player(name), new PlayerVisibility(true, isYou, true, isRival,
            isClubmate ? new[] { Name.From("Example Crew") } : Array.Empty<Name>()), figure, figures ?? new PlayerFigures(), onMonday);
    }

    private static LeaderboardPage Board(LeaderboardKind board, int players, params LeaderboardRow[] rows)
    {
        return new LeaderboardPage(new LeaderboardsSummary(ReadAt, players),
            board == LeaderboardKind.NetScore ? new[] { LeaderboardKind.NetScore } : WithPumbility, board,
            LeaderboardFilter.Everyone, rows, players, 1, Math.Max(1, (players + 49) / 50), null, null,
            Array.Empty<Name>(), new BoardsSoFar(24, 130));
    }

    private void SignIn()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(_viewer);
    }

    private IRenderedComponent<Rankings> Open(LeaderboardPage page, MixEnum mix = MixEnum.Phoenix2, string query = "")
    {
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .Callback<MediatR.IRequest<LeaderboardPage>, CancellationToken>((q, _) => _asked = (GetLeaderboardQuery)q)
            .ReturnsAsync(page);
        Services.GetRequiredService<NavigationManager>().NavigateTo(Path + query);
        return RenderComponent<Rankings>();
    }

    private static string[] Texts(IEnumerable<IElement> elements)
    {
        return elements.Select(e => string.Join(' ', e.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .ToArray();
    }

    private static string[] Cells(IElement row) => Texts(row.Children.Skip(2).Take(row.Children.Length - 3));

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "PAGE-002")]
    public void TheAnswerBringsTheMixsOwnColorsWithIt(MixEnum mix)
    {
        Services.GetRequiredService<ShellContext>().ThemeMix = mix;

        var cut = Open(Board(LeaderboardKind.Pumbility, 60), mix);

        Assert.Equal(RenderComponent<MudThemeProvider>(p => p.Add(t => t.Theme, MixThemes.ThemeFor(mix))).Markup, cut.FindComponent<MudThemeProvider>().Markup);
        Assert.Contains("--mud-palette-primary:", cut.Markup);
    }

    [Theory]
    [InlineData(1, "1 player so far")]
    [InlineData(13, "13 players so far")]
    [InlineData(19, "19 players so far")]
    [InlineData(20, "20 players")]
    [InlineData(523, "523 players")]
    [InlineData(1_204, "1,204 players")]
    [Trait("Verifies", "BOARDS-001")]
    public void TheHeaderSaysWhenTheBoardsWereReadAndHowManyPlayersAreOnThem(int players, string expected)
    {
        var cut = Open(Board(LeaderboardKind.Pumbility, players), MixEnum.Rise);

        Assert.Equal("PIU Scores Leaderboards", cut.Find("h4").TextContent);
        Assert.Equal($"Last Updated · {ReadAt.ToLocalTime():g} · {expected}", cut.Find(".olb-subtitle").TextContent);
        var pages = cut.FindAll(".olb-section-nav a");
        Assert.Equal(new[]
            {
                ("/Leaderboards", "Overview", null), (Path, "Leaderboards: Rankings", "page"), ("/Leaderboards/Challenges", "Weekly & Daily", null),
                ("/Leaderboards/Numbers", "By the Numbers", null), ("/Leaderboards/HowItsCounted", "How It's Counted", null)
            },
            pages.Select(p => (p.GetAttribute("href")!, p.TextContent.Trim(), p.GetAttribute("aria-current"))));
        Assert.Contains("mud-button-outlined", pages[0].ClassName);
        Assert.Contains("mud-button-filled", pages[1].ClassName);
        Assert.Equal("Leaderboards: Rankings", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "BOARDS-001")]
    public void AnOlderMixHasRankingsAlone(MixEnum mix)
    {
        var page = Assert.Single(Open(Board(LeaderboardKind.NetScore, 30), mix).FindAll(".olb-section-nav a"));

        Assert.Equal((Path, "Leaderboards: Rankings"), (page.GetAttribute("href"), page.TextContent.Trim()));
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility)]
    [InlineData(LeaderboardKind.Completion)]
    [InlineData(LeaderboardKind.Hardmode)]
    [InlineData(LeaderboardKind.CoOp)]
    [InlineData(LeaderboardKind.ChartFirsts)]
    [Trait("Verifies", "BOARDS-019")]
    public void ARowSaysHowManyPlacesItsPlayerMoved(LeaderboardKind board)
    {
        var cut = Open(Board(board, 30, Row(1, "PlayerOne", 900, onMonday: 1), Row(2, "PlayerTwo", 800, onMonday: 6),
            Row(3, "PlayerThree", 700, onMonday: 2), Row(4, "PlayerNew", 600)));

        Assert.Equal(new[] { "#1", "#2 ▲4", "#3 ▼1", "#4" },
            cut.FindAll(".lb-place").Select(p => string.Join(' ', p.Children.Select(c => c.TextContent.Trim()))));
        Assert.Equal(new[] { "olb-delta-up", "olb-delta-down" }, cut.FindAll(".lb-place span").Select(s => s.ClassName));
    }

    [Theory]
    [InlineData(27, 31, 56)]
    [InlineData(104, 105, 56)]
    [InlineData(256, 214, 64)]
    [InlineData(256, 101, 72)]
    [InlineData(1204, 1204, 56)]
    [Trait("Verifies", "BOARDS-019")]
    public void TheNameMakesRoomForALongArrowOnAPhone(int place, int onMonday, int width)
    {
        var cut = Open(Board(LeaderboardKind.Pumbility, 1300, Row(1, "PlayerOne", 900), Row(place, "PlayerTwo", 800, onMonday: onMonday)));

        Assert.StartsWith($"--olb-grid-cols-500:{width}px ", cut.Find(".lb-rows").GetAttribute("style")!.Split(';')[2]);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.Pumbility, "PUMBILITY · All", "Your best 50 charts, added up.")]
    [InlineData(MixEnum.Phoenix, LeaderboardKind.SinglesPumbility, "PUMBILITY · Singles", "Your best 50 singles, added up.")]
    [InlineData(MixEnum.RiseArcade, LeaderboardKind.DoublesPumbility, "PUMBILITY · Doubles", "Your best 50 doubles, added up.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.DoublesPumbility, "PUMBILITY · H. Doubles", "Your best 50 half-doubles, added up.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.Completion, "Leaderboards: Completion",
        "Every chart you've passed, singles and doubles, added up at its PUMBILITY.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.Hardmode, "Hardmode · All", "Your best 50 from this week's Hardmode charts.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.SinglesHardmode, "Hardmode · Singles", "Your best 50 from this week's Hardmode charts.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.DoublesHardmode, "Hardmode · Doubles", "Your best 50 from this week's Hardmode charts.")]
    [InlineData(MixEnum.Phoenix, LeaderboardKind.CoOp, "Leaderboards: Co-Op Completion",
        "Your CO-OP Rating as a share of a Perfect Game on every co-op.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.ChartFirsts, "Chart #1s",
        "Charts where you have the best score on PIU Scores, counting only charts three or more players have a score on.")]
    [InlineData(MixEnum.XX, LeaderboardKind.NetScore, "Net Score", "Every score you've recorded, added up.")]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-012")]
    public void EachBoardIsNamedAndSaysWhatItAddsUp(MixEnum mix, LeaderboardKind board, string title, string line)
    {
        var cut = Open(Board(board, 30), mix);

        Assert.Equal($"{mix.GetName()} · {title}", cut.Find(".sbd-eyebrow").TextContent);
        Assert.Equal(line, cut.Find(".lb-say").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    public void TheBoardsAndThePoolsAreLinksThatKeepTheCrowdAndDropTheSearch()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.SinglesPumbility, 30) with { Filter = new LeaderboardFilter(LeaderboardCrowd.Rivals) },
            MixEnum.Rise, "?t=sng&who=rivals&find=neon&page=2");

        var groups = cut.FindAll(".lb-seg");
        Assert.Equal(new[] { ("PUMBILITY", Path + "?who=rivals", "true"), ("Leaderboards: Completion", Path + "?b=comp&who=rivals", null) },
            groups[0].Children.Select(a => (a.TextContent.Trim(), a.GetAttribute("href")!, a.GetAttribute("aria-current"))));
        Assert.Equal(new[]
            {
                ("All", Path + "?who=rivals", null), ("Singles", Path + "?t=sng&who=rivals", "true"),
                ("H. Doubles", Path + "?t=dbl&who=rivals", null)
            },
            groups[1].Children.Select(a => (a.TextContent.Trim(), a.GetAttribute("href")!, a.GetAttribute("aria-current"))));
        Assert.Equal(new GetLeaderboardQuery(MixEnum.Rise, LeaderboardKind.SinglesPumbility,
            new LeaderboardFilter(LeaderboardCrowd.Rivals), "neon", 2), _asked);
    }

    [Theory]
    [InlineData("?b=comp", LeaderboardKind.Completion)]
    [InlineData("?b=hard", LeaderboardKind.Hardmode)]
    [InlineData("?b=hard&t=sng", LeaderboardKind.SinglesHardmode)]
    [InlineData("?b=hard&t=dbl", LeaderboardKind.DoublesHardmode)]
    [InlineData("?b=coop&t=sng", LeaderboardKind.CoOp)]
    [InlineData("?b=firsts", LeaderboardKind.ChartFirsts)]
    [InlineData("?t=dbl", LeaderboardKind.DoublesPumbility)]
    [InlineData("?b=nothing", LeaderboardKind.Pumbility)]
    [InlineData("", LeaderboardKind.Pumbility)]
    [Trait("Verifies", "BOARDS-004")]
    public void ALinkOpensTheBoardItNames(string query, LeaderboardKind expected)
    {
        Open(Board(expected, 30), query: query);

        Assert.Equal(expected, _asked!.Board);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    public void AnOlderMixHasNetScoreAndNothingElseToPick()
    {
        var cut = Open(Board(LeaderboardKind.NetScore, 30), MixEnum.XX);

        var pick = Assert.Single(cut.FindAll(".lb-seg a"));
        Assert.Equal(("Net Score", Path), (pick.TextContent.Trim(), pick.GetAttribute("href")));
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, "21.63", "17,828")]
    [InlineData(LeaderboardKind.SinglesPumbility, "20.50", "17,001")]
    [InlineData(LeaderboardKind.DoublesPumbility, "22.00", "16,501")]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "RATING-015")]
    public void APumbilityRowShowsPlaystyleChartsTheLevelOfThePoolAndThePool(LeaderboardKind board, string level,
        string pumbility)
    {
        var figures = new PlayerFigures
        {
            Playstyle = RecapPlayerType.Competitive, ChartsPassed = 1_412, CompetitiveLevel = 21.63,
            SinglesCompetitiveLevel = 20.5, DoublesCompetitiveLevel = 21.999
        };
        var figure = board switch
        {
            LeaderboardKind.SinglesPumbility => 17_001.25, LeaderboardKind.DoublesPumbility => 16_500.75, _ => 17_828.40
        };

        var cut = Open(Board(board, 30, Row(1, "PlayerTen", figure, figures), Row(2, "PlayerNew", 300, new PlayerFigures { ChartsPassed = 3 })));

        Assert.Equal(new[] { "#", "Player", "Leaderboards: Playstyle", "Leaderboards: Charts", "Comp Lv", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "Competitive CP", "1,412", level, pumbility }, Cells(rows[0]));
        Assert.Equal("—", Cells(rows[1])[0]);
        Assert.StartsWith("/Player/", rows[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("PlayerTen", rows[0].QuerySelector(".user-label-name")!.TextContent);
        Assert.NotNull(rows[0].QuerySelector("img.user-label-avatar"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public void ACompletionRowShowsPlaystyleChartsAverageAndTotalAndADashForWhatIsNotKnown()
    {
        var known = new PlayerFigures
            { Playstyle = RecapPlayerType.PassPusher, SinglesAndDoublesPassed = 400, CompletionPerChart = 225.4925 };

        var cut = Open(Board(LeaderboardKind.Completion, 30, Row(1, "PlayerNine", 90_197, known), Row(2, "PlayerNew", 50_000)));

        Assert.Equal(new[] { "#", "Player", "Leaderboards: Playstyle", "Leaderboards: Charts", "Leaderboards: Average", "Total", "" }, Texts(cut.Find(".olb-grid-head").Children));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "Pass Pusher PP", "400", "225", "90,197" }, Cells(rows[0]));
        Assert.Equal(new[] { "—", "—", "—", "50,000" }, Cells(rows[1]));
        Assert.Empty(cut.FindAll("[data-open-row]"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "BOARDS-010")]
    public void ANetScoreRowShowsTheGradesAndTheScoreAndOpens()
    {
        var figures = new PlayerFigures { Legacy = new LegacyScoreTotals(Guid.NewGuid(), 12_345_678, 9, 9, 9, 4, 1_001, 2, 1_585) };
        var row = Row(1, "PlayerTen", 12_345_678, figures);

        var cut = Open(Board(LeaderboardKind.NetScore, 30, row), MixEnum.XX);

        Assert.Equal(new[] { "#", "Player", "SSS / SS / S / A", "Net Score", "" }, Texts(cut.Find(".olb-grid-head").Children));
        Assert.Equal(new[] { "4 / 1,001 / 2 / 1,585", "12,345,678" }, Cells(cut.Find(".olb-grid-row")));
        Assert.Equal(row.Player.Id.ToString(), cut.Find("[data-open-row]").GetAttribute("data-open-row"));
        cut.HasWhatItsScriptLooksFor(".olb-grid-row [data-open-row]", "script[src*='js/open-rows.js']");
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, new[] { "olb-hide-phone", "olb-hide-narrow", "olb-hide-phone", "" }, 4, 3)]
    [InlineData(LeaderboardKind.Completion, new[] { "olb-hide-phone", "olb-hide-phone", "olb-hide-narrow", "" }, 4, 3)]
    [InlineData(LeaderboardKind.Hardmode, new[] { "olb-hide-phone", "olb-hide-narrow", "" }, 3, 2)]
    [InlineData(LeaderboardKind.CoOp, new[] { "olb-hide-phone", "" }, 2, 2)]
    [InlineData(LeaderboardKind.ChartFirsts, new[] { "olb-hide-phone", "olb-hide-narrow", "" }, 3, 2)]
    [InlineData(LeaderboardKind.NetScore, new[] { "olb-hide-phone", "" }, 2, 2)]
    [Trait("Verifies", "BOARDS-006")]
    public void ANarrowScreenLosesTheSameColumnsInTheHeadAndInTheRows(LeaderboardKind board, string[] hidden, int wide,
        int narrow)
    {
        var cut = Open(Board(board, 30, Row(1, "PlayerTen", 900)), board == LeaderboardKind.NetScore ? MixEnum.XX : MixEnum.Phoenix2);

        string[] HiddenIn(string selector) => cut.Find(selector).Children.Skip(2).SkipLast(1)
            .Select(c => c.ClassList.FirstOrDefault(name => name.StartsWith("olb-hide-")) ?? string.Empty).ToArray();

        Assert.Equal(hidden, HiddenIn(".olb-grid-head"));
        Assert.Equal(hidden, HiddenIn(".olb-grid-row"));
        var grid = cut.Find(".lb-rows").GetAttribute("style")!.Split(';');
        Assert.Equal(wide, grid[0].Split(' ').Count(c => c == "1fr"));
        Assert.Equal(narrow, grid[1].Split(' ').Count(c => c == "1fr"));
        Assert.StartsWith("--olb-grid-cols-500:56px minmax(0,1fr) auto ", grid[2]);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public void ASignedInViewerFindsTheirCrowdsAsLinks()
    {
        SignIn();
        var page = Board(LeaderboardKind.Completion, 30) with
        {
            Country = Name.From("United States of America"), Communities = new[] { Name.From("Example Crew"), Name.From("R&D") },
            Filter = new LeaderboardFilter(LeaderboardCrowd.Community, Name.From("R&D"))
        };

        var cut = Open(page, query: "?b=comp&community=R%26D&page=2");

        Assert.Equal(new[]
            {
                ("Everyone", Path + "?b=comp", false), ("Rivals", Path + "?b=comp&who=rivals", false),
                ("United States", Path + "?b=comp&who=country", false),
                ("Example Crew", Path + "?b=comp&community=Example%20Crew", false),
                ("R&D", Path + "?b=comp&community=R%26D", true)
            },
            cut.FindAll(".cld-chip").Select(c => (c.TextContent.Trim(), c.GetAttribute("href")!, c.ClassList.Contains("cld-chip-on"))));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    [Trait("Verifies", "BOARDS-009")]
    public void AVisitorHasNoChipsAndNoPlaceButCanStillSearch()
    {
        var cut = Open(Board(LeaderboardKind.Pumbility, 30, Row(1, "PlayerTen", 900)));

        Assert.Empty(cut.FindAll(".cld-chip"));
        Assert.Empty(cut.FindAll(".cld-standing"));
        Assert.Empty(cut.FindAll(".mom-legend"));
        Assert.NotNull(cut.Find("form.lb-find input[name=find]"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public void AViewerWithNoCountryAndNoCommunityHasEveryoneAndRivals()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.Pumbility, 30));

        Assert.Equal(new[] { "Everyone", "Rivals" }, Texts(cut.FindAll(".cld-chip")));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-008")]
    public void EnterInTheBoxAsksForTheSameBoardWithTheSearchInTheAddress()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.DoublesPumbility, 60) with { Filter = new LeaderboardFilter(LeaderboardCrowd.Rivals) },
            query: "?t=dbl&who=rivals&find=neon&page=2");

        var form = cut.Find("form.lb-find");
        Assert.Equal((Path, "get"), (form.GetAttribute("action"), form.GetAttribute("method")));
        Assert.Equal(new[] { ("t", "dbl"), ("who", "rivals"), ("find", "neon") },
            form.QuerySelectorAll("input").Select(i => (i.GetAttribute("name")!, i.GetAttribute("value")!)));
    }

    [Theory]
    [InlineData("?find=neon", "No player here matches \"neon\".")]
    [InlineData("", "Nobody is on this board yet.")]
    [Trait("Verifies", "BOARDS-008")]
    [Trait("Verifies", "BOARDS-012")]
    public void ABoardWithNoRowsSaysWhy(string query, string expected)
    {
        Assert.Equal(expected, Open(Board(LeaderboardKind.Pumbility, 0), query: query).Find(".lb-rows p").TextContent);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-008")]
    public void ThePagerLinksEveryPageWithWhatIsPicked()
    {
        var cut = Open(Board(LeaderboardKind.Completion, 104) with { Page = 3 }, query: "?b=comp&page=3");

        Assert.Equal(new[]
            {
                (Path + "?b=comp&page=2#board", "", "Previous page"), (Path + "?b=comp#board", "1", null),
                (Path + "?b=comp&page=2#board", "2", null), (Path + "?b=comp&page=3#board", "3", null)
            },
            cut.FindAll(".lb-pager a").Select(a => (a.GetAttribute("href")!, a.TextContent.Trim(), a.GetAttribute("aria-label"))));
        Assert.Equal("3", cut.Find(".lb-pager .on").TextContent);
        Assert.Single(cut.FindAll(".lb-pager .off"));
        Assert.Empty(Open(Board(LeaderboardKind.Completion, 50)).FindAll(".lb-pager"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-009")]
    [Trait("Verifies", "THEME-007")]
    public void YourPlaceIsColoredAsThePlaceIsAndLeadsToYourRow()
    {
        SignIn();
        var page = Board(LeaderboardKind.Pumbility, 93, Row(1, "PlayerTen", 900), Row(47, "", 800, isYou: true, player: _viewer))
            with { Standing = new LeaderboardStanding(47, 2) };

        var cut = Open(page, query: "?find=ten");

        var standing = cut.Find("a.cld-standing");
        Assert.Equal(Path + "?page=2#you", standing.GetAttribute("href"));
        Assert.Equal("#47 of 93 PUMBILITY · All · jump to your row", Texts(new[] { standing })[0]);
        Assert.Equal("color:var(--rarity-emerald);", standing.QuerySelector(".cld-standing-place")!.GetAttribute("style"));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal("you", rows[1].Id);
        Assert.Equal(("#47", "color:var(--rarity-emerald);"),
            (rows[1].QuerySelector("b")!.TextContent, rows[1].QuerySelector("b")!.GetAttribute("style")));
        Assert.Equal(("#1", "color:var(--rarity-prism);"),
            (rows[0].QuerySelector("b")!.TextContent, rows[0].QuerySelector("b")!.GetAttribute("style")));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    [Trait("Verifies", "BOARDS-009")]
    public void ACountOfPlayersIsGroupedAndAPlaceIsNot()
    {
        SignIn();
        var page = Board(LeaderboardKind.Pumbility, 3_019, Row(2_988, "", 800, isYou: true, player: _viewer, onMonday: 4_100))
            with { Standing = new LeaderboardStanding(2_988, 60) };

        var cut = Open(page);

        Assert.Equal("#2988 of 3,019", cut.Find(".cld-standing-place").TextContent);
        Assert.Equal("#2988▲1112", Assert.Single(Texts(cut.FindAll(".lb-place"))));
    }

    [Theory]
    [InlineData(MixEnum.Rise, LeaderboardKind.DoublesPumbility, "You haven't scored a half-double yet.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.SinglesPumbility, "You're not on this board yet.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.DoublesPumbility, "You're not on this board yet.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.Hardmode, "You're not on this board yet.")]
    [InlineData(MixEnum.Phoenix, LeaderboardKind.CoOp, "Pass a co-op and you'll be on this board.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.ChartFirsts, "You're not on this board yet.")]
    [Trait("Verifies", "BOARDS-009")]
    public void AViewerWithNoRowIsToldSo(MixEnum mix, LeaderboardKind board, string expected)
    {
        SignIn();

        var cut = Open(Board(board, 30), mix);

        Assert.Equal(expected, cut.Find(".cld-standing").TextContent.Trim());
        Assert.Empty(cut.FindAll("a.cld-standing"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    public void RowsAreMarkedAsYouYourRivalsAndYourCommunitiesAndTheLegendNamesTheMarksOnThePage()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.Pumbility, 30, Row(1, "PlayerOne", 900, isRival: true, isClubmate: true),
            Row(2, "", 800, isYou: true, player: _viewer), Row(3, "PlayerTwo", 700, isClubmate: true), Row(4, "PlayerThree", 600)));

        Assert.Equal(new[] { "is-both", "weekly-lb-me", "is-community", "" },
            cut.FindAll(".olb-grid-row").Select(r => r.ClassName!.Replace("olb-grid-row", "").Trim()));
        Assert.Equal(new[]
            {
                "PlayerOne — your rival, and in your communities", "PlayerTwelve", "PlayerTwo — in your communities", "PlayerThree"
            },
            cut.FindAll(".olb-grid-row").Select(r => r.GetAttribute("title")));
        Assert.Equal(new[] { "You", "Leaderboards: Both", "Your Communities" }, Texts(cut.Find(".mom-legend").Children));
    }

    [Theory]
    [InlineData(1, LeaderboardCrowd.Everyone, "1 player so far")]
    [InlineData(13, LeaderboardCrowd.Everyone, "13 players so far")]
    [InlineData(20, LeaderboardCrowd.Everyone, "Leaderboards: 20 players")]
    [InlineData(50, LeaderboardCrowd.Everyone, "Leaderboards: 50 players")]
    [InlineData(51, LeaderboardCrowd.Everyone, "51 players · 50 per page")]
    [InlineData(3_019, LeaderboardCrowd.Everyone, "3,019 players · 50 per page")]
    [InlineData(7, LeaderboardCrowd.Rivals, "Leaderboards: 7 players")]
    [InlineData(1, LeaderboardCrowd.Rivals, "Leaderboards: 1 player")]
    [Trait("Verifies", "BOARDS-012")]
    public void TheBoardSaysHowManyItRanks(int players, LeaderboardCrowd crowd, string expected)
    {
        var cut = Open(Board(LeaderboardKind.Pumbility, players) with { Filter = new LeaderboardFilter(crowd) }, MixEnum.Rise);

        Assert.Equal(expected, cut.Find(".mom-board-count").TextContent);
        Assert.DoesNotContain("%", cut.Find(".lb-page").TextContent);
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, true)]
    [InlineData(LeaderboardKind.SinglesPumbility, true)]
    [InlineData(LeaderboardKind.Completion, false)]
    [InlineData(LeaderboardKind.SinglesHardmode, false)]
    [InlineData(LeaderboardKind.CoOp, false)]
    [InlineData(LeaderboardKind.ChartFirsts, false)]
    [Trait("Verifies", "BOARDS-010")]
    public void OnlyAPumbilityRowCarriesAButton(LeaderboardKind board, bool opens)
    {
        var cut = Open(Board(board, 30, Row(1, "PlayerTen", 900)));

        Assert.Equal(opens ? 1 : 0, cut.FindAll("button[data-open-row][aria-expanded=false][aria-label='Top charts']").Count);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    public void Phoenix2OffersHardmodeAndCoOpAndAPickKeepsTheCrowdAlone()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.SinglesHardmode, 93) with
        {
            Boards = OnPhoenix2, Filter = new LeaderboardFilter(LeaderboardCrowd.Rivals)
        }, query: "?b=hard&t=sng&who=rivals&find=neon&page=2");

        Assert.Equal(new[]
            {
                ("PUMBILITY", Path + "?who=rivals", null), ("Leaderboards: Completion", Path + "?b=comp&who=rivals", null),
                ("Hardmode", Path + "?b=hard&who=rivals", "true"), ("CO-OP", Path + "?b=coop&who=rivals", null)
            }, Picks(cut, 0));
        Assert.Equal(new[]
            {
                ("All", Path + "?b=hard&who=rivals", null), ("Singles", Path + "?b=hard&t=sng&who=rivals", "true"),
                ("Doubles", Path + "?b=hard&t=dbl&who=rivals", null)
            }, Picks(cut, 1));
        Assert.Equal(new[]
            {
                ("PIU Scores", Path + "?b=hard&t=sng&who=rivals", "true"),
                ("Official Boards", Path + "?b=hard&t=sng&l=official&who=rivals", null)
            }, Picks(cut, 2));
    }

    [Theory]
    [InlineData(MixEnum.Rise, LeaderboardKind.ChartFirsts, "Chart #1s", "?b=firsts")]
    [InlineData(MixEnum.Phoenix, LeaderboardKind.CoOp, "CO-OP", "?b=coop")]
    [Trait("Verifies", "BOARDS-004")]
    public void AnotherMixsOwnBoardStandsAfterCompletionWithNoPools(MixEnum mix, LeaderboardKind own, string name,
        string query)
    {
        var cut = Open(Board(own, 30) with { Boards = WithPumbility.Append(own).ToArray() }, mix, query);

        Assert.Single(cut.FindAll(".lb-seg"));
        Assert.Equal(new[] { ("PUMBILITY", Path, null), ("Leaderboards: Completion", Path + "?b=comp", null), (name, Path + query, "true") },
            Picks(cut, 0));
    }

    private static (string, string, string?)[] Picks(IRenderedComponent<Rankings> cut, int group)
    {
        return cut.FindAll(".lb-seg")[group].Children
            .Select(a => (a.TextContent.Trim(), a.GetAttribute("href")!, a.GetAttribute("aria-current"))).ToArray();
    }

    [Theory]
    [InlineData(LeaderboardKind.Hardmode, "11 / 50", "16,912")]
    [InlineData(LeaderboardKind.SinglesHardmode, "7 / 50", "9,001")]
    [InlineData(LeaderboardKind.DoublesHardmode, "4 / 50", "8,120")]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "RATING-014")]
    public void AHardmodeRowShowsPlaystyleWhatThePoolHoldsAndItsTotal(LeaderboardKind board, string held, string total)
    {
        var figures = new PlayerFigures
        {
            Playstyle = RecapPlayerType.PassRefiner, HardmodeHeld = 11, SinglesHardmodeHeld = 7, DoublesHardmodeHeld = 4
        };
        var figure = board switch
        {
            LeaderboardKind.SinglesHardmode => 9_001.25, LeaderboardKind.DoublesHardmode => 8_120.4, _ => 16_911.75
        };

        var cut = Open(Board(board, 30, Row(1, "PlayerTen", figure, figures), Row(2, "PlayerNew", 300)));

        Assert.Equal(new[] { "#", "Player", "Leaderboards: Playstyle", "Leaderboards: held", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "Pass Refiner PR", held, total }, Cells(rows[0]));
        Assert.Equal(new[] { "—", "0 / 50", "300" }, Cells(rows[1]));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "BOARDS-014")]
    public void ACoOpRowShowsTheCoOpsPassedAndTheShareToOneDecimal()
    {
        var cut = Open(Board(LeaderboardKind.CoOp, 30, Row(1, "PlayerFifteen", 37.5, new PlayerFigures { CoOpsPassed = 51 }),
            Row(2, "PlayerNew", 10.0)));

        Assert.Equal(new[] { "#", "Player", "Co-ops passed", "Leaderboards: Completion", "" }, Texts(cut.Find(".olb-grid-head").Children));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "51", "37.5%" }, Cells(rows[0]));
        Assert.Equal(new[] { "—", "10.0%" }, Cells(rows[1]));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public void AChartFirstsRowShowsTheChartsPlayedTheShareAndHowMany()
    {
        var figures = new PlayerFigures { ChartFirsts = 214, ChartsPlayed = 1_326, ChartFirstsShare = 100 * 214 / 446.0 };

        var cut = Open(Board(LeaderboardKind.ChartFirsts, 30, Row(1, "PlayerSixteen", 214, figures)), MixEnum.Rise);

        Assert.Equal(new[] { "#", "Player", "Charts Played", "share", "#1s", "" }, Texts(cut.Find(".olb-grid-head").Children));
        Assert.Equal(new[] { "1,326", "48.0%", "214" }, Cells(cut.Find(".olb-grid-row")));
    }

    private void GivenOfficial(params OfficialHardmodeRow[] rows)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialHardmodeBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialRankingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialRankingsRecord(ReadAt, true, rows.Take(1).Select(r =>
                new OfficialRankingRecord(1, null, r.Player, 0, 0, RecapPlayerType.PassPusher)).ToArray()));
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RivalSubject(Guid.NewGuid(), null, "tagfifteen#02", "TAGFIFTEEN", null, true, default, ReadAt)
            });
    }

    private static OfficialHardmodeRow Official(int place, string tag, double hardmode, int held = 50, Guid? account = null)
    {
        return new OfficialHardmodeRow(place,
            new OfficialPlayerRecord(place, tag, new Uri($"https://example.com/{place}.png"), account), hardmode, held);
    }

    private IRenderedComponent<Rankings> OpenOfficial(string query = "?b=hard&l=official",
        LeaderboardKind board = LeaderboardKind.Hardmode)
    {
        return Open(Board(board, 93, Row(1, "PlayerTen", 900)) with
        {
            Boards = OnPhoenix2, Standing = new LeaderboardStanding(59, 2)
        }, query: query);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-013")]
    [Trait("Verifies", "BOARDS-003")]
    public void OfficialBoardsRanksTheBoardPlayersAloneByTagAndTiesShareAPlace()
    {
        SignIn();
        GivenOfficial(Official(1, "TAGONE#01", 16_911.6), Official(2, "TAGFIFTEEN#02", 9_000, 41), Official(3, "TAGEIGHT#03", 9_000, 40),
            Official(4, "TAGFOUR#04", 512.5, 3, Guid.NewGuid()));

        var cut = OpenOfficial();

        Assert.Equal("Phoenix 2 · Hardmode · All · Official Boards", cut.Find(".sbd-eyebrow").TextContent);
        Assert.Equal("Leaderboards: 4 players", cut.Find(".mom-board-count").TextContent);
        Assert.Equal(new[] { "#", "Player", "Leaderboards: Playstyle", "Leaderboards: held", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "#1 TAGONE", "#2 TAGEIGHT", "#2 TAGFIFTEEN", "#4 TAGFOUR" },
            rows.Select(r => $"{r.QuerySelector(".lb-place")!.TextContent.Trim()} {r.QuerySelector(".olb-player-name")!.TextContent.Trim()}"));
        Assert.Equal(new[] { "Pass Pusher PP", "50 / 50", "16,912" }, Cells(rows[0]));
        Assert.Equal(new[] { "—", "41 / 50", "9,000" }, Cells(rows[2]));
        Assert.All(rows, r => Assert.Empty(r.QuerySelectorAll("a, button")));
        Assert.Empty(cut.FindAll(".olb-delta-up, .olb-delta-down"));
        Assert.Equal("https://example.com/1.png", rows[0].QuerySelector("img")!.GetAttribute("src"));
        Assert.Empty(cut.FindAll(".cld-chip"));
        Assert.Empty(cut.FindAll(".cld-standing"));
        Assert.Empty(cut.FindAll(".mud-tooltip-root"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-013")]
    [Trait("Verifies", "BOARDS-003")]
    public void OfficialTotalsThatDifferOnlyInTheLastBitShareAPlace()
    {
        GivenOfficial(Official(1, "TAGTWO#02", 387.18 + (372.32 + 356.64)), Official(2, "TAGONE#01", 387.18 + 372.32 + 356.64),
            Official(3, "TAGTHREE#03", 900));

        Assert.Equal(new[] { "#1 TAGONE", "#1 TAGTWO", "#3 TAGTHREE" }, OpenOfficial().FindAll(".olb-grid-row")
            .Select(r => $"{r.QuerySelector(".lb-place")!.TextContent.Trim()} {r.QuerySelector(".olb-player-name")!.TextContent.Trim()}"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-013")]
    public void ALinkedTagIsMarkedWhenItsAccountShowsAndARivalsTagIsMarkedAsARivals()
    {
        SignIn();
        GivenOfficial(Official(1, "TAGONE#01", 900), Official(2, "TAGFIFTEEN#02", 800), Official(3, "TAGFOUR#04", 700, account: Guid.NewGuid()));

        var cut = OpenOfficial();

        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "", "is-rival", "" }, rows.Select(r => r.ClassName!.Replace("olb-grid-row", "").Trim()));
        Assert.Equal("TAGFIFTEEN#02 — your rival", rows[1].GetAttribute("title"));
        Assert.Equal(new[] { "Rival" }, Texts(cut.Find(".mom-legend").Children));
        Assert.Equal(new[] { false, false, true }, rows.Select(r => r.TextContent.Contains("Linked to a site account")));
    }

    [Theory]
    [InlineData("?b=hard&l=official", LeaderboardKind.Hardmode, null, "All")]
    [InlineData("?b=hard&t=sng&l=official", LeaderboardKind.SinglesHardmode, ChartType.Single, "Singles")]
    [InlineData("?b=hard&t=dbl&l=official", LeaderboardKind.DoublesHardmode, ChartType.Double, "Doubles")]
    [Trait("Verifies", "BOARDS-013")]
    public void TheOfficialListFollowsThePoolAndIsReadAsTheHardmodePageReadsIt(string query, LeaderboardKind board,
        ChartType? pool, string rankings)
    {
        GivenOfficial(Official(1, "TAGONE#01", 900, 22));

        var cut = OpenOfficial(query, board);

        Assert.Equal(board, _asked!.Board);
        Mediator.Verify(m => m.Send(new GetOfficialHardmodeBoardQuery(MixEnum.Phoenix2, pool), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetOfficialRankingsQuery(MixEnum.Phoenix2, rankings), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new[] { "Pass Pusher PP", "22 / 50", "900" }, Cells(cut.Find(".olb-grid-row")));
        Assert.Equal(new[] { null, "true" }, Picks(cut, 2).Select(p => p.Item3));
        Assert.All(Picks(cut, 1), p => Assert.EndsWith("&l=official", p.Item2));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-013")]
    [Trait("Verifies", "BOARDS-008")]
    public void TheOfficialListIsFiftyRowsAPageAndIsSearchedWhole()
    {
        GivenOfficial(Enumerable.Range(1, 104).Select(i => Official(i, i == 71 ? "TAGFIFTEEN#02" : $"BOARD{i:000}#9", 10_000 - i)).ToArray());

        var third = OpenOfficial("?b=hard&l=official&page=3");
        Assert.Equal(new[] { "#101", "#102", "#103", "#104" }, third.FindAll(".lb-place").Select(p => p.TextContent.Trim()));
        Assert.Equal("104 players · 50 per page", third.Find(".mom-board-count").TextContent);
        Assert.Equal(Path + "?b=hard&l=official&page=2#board", third.FindAll(".lb-pager a")[0].GetAttribute("href"));

        var found = OpenOfficial("?b=hard&l=official&find=fifteen");
        Assert.Equal("#71", Assert.Single(found.FindAll(".lb-place")).TextContent.Trim());
        Assert.Equal(new[] { ("b", "hard"), ("l", "official"), ("find", "fifteen") },
            found.FindAll("form.lb-find input").Select(i => (i.GetAttribute("name")!, i.GetAttribute("value")!)));
        Assert.Equal("No player here matches \"nobody\".",
            OpenOfficial("?b=hard&l=official&find=nobody").Find(".lb-rows p").TextContent);
    }

    [Theory]
    [InlineData("?b=hard", true)]
    [InlineData("?b=hard&l=official", true)]
    [InlineData("?b=hard", false)]
    [InlineData("?b=hard&l=official", false)]
    [Trait("Verifies", "BOARDS-013")]
    public void TheWayToTheHardmodeListIsThereOnlyForSomebodySignedIn(string query, bool isSignedIn)
    {
        if (isSignedIn) SignIn();
        GivenOfficial(Official(1, "TAGONE#01", 900));

        var line = OpenOfficial(query).Find(".lb-say");

        Assert.StartsWith(query.Contains("official")
            ? "Official-board players. Their pools are rebuilt from the mirrored chart boards, which only exist at level 20 and up — so a board player's Hardmode pool is level-20-plus by construction."
            : "Your best 50 from this week's Hardmode charts.", line.TextContent);
        Assert.Equal(isSignedIn ? new[] { ("See the list →", "/Pumbility/Hardmode#qualifying") } : Array.Empty<(string, string)>(),
            line.QuerySelectorAll("a").Select(a => (a.TextContent, a.GetAttribute("href")!)));
        if (isSignedIn) Assert.EndsWith(". See the list →", line.TextContent.Trim());
    }
}
