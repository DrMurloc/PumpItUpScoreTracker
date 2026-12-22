using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using ScoreTracker.Web.Services;
using Xunit;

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

    private readonly User _viewer = Player("PlayerTwelve", "Chile");
    private GetLeaderboardQuery? _asked;

    public LeaderboardRankingsPageTests()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetCountryImage(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Uri("https://example.com/chile.png"));
        Services.AddSingleton(users.Object);
        Services.AddScoped<ShellContext>();
        ComponentFactories.AddStub<LeaderboardOpenRows>();
        SetRendererInfo(new RendererInfo("Static", false));
    }

    private static User Player(string name, string? country = null) => new(Guid.NewGuid(), Name.From(name), true, null,
        new Uri("https://example.com/p.png"), country == null ? null : (Name?)Name.From(country));

    private static LeaderboardRow Row(int place, string name, double figure, PlayerFigures? figures = null,
        bool isYou = false, bool isRival = false, bool isClubmate = false, User? player = null)
    {
        return new LeaderboardRow(place, player ?? Player(name), new PlayerVisibility(true, isYou, true, isRival,
            isClubmate ? new[] { Name.From("Example Crew") } : Array.Empty<Name>()), figure, figures ?? new PlayerFigures());
    }

    private static LeaderboardPage Board(LeaderboardKind board, int players, params LeaderboardRow[] rows)
    {
        return new LeaderboardPage(new LeaderboardsSummary(ReadAt, players),
            board == LeaderboardKind.NetScore ? new[] { LeaderboardKind.NetScore } : WithPumbility, board,
            LeaderboardFilter.Everyone, rows, players, 1, Math.Max(1, (players + 49) / 50), null, null,
            Array.Empty<Name>());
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
    [InlineData(1, "1 player so far")]
    [InlineData(13, "13 players so far")]
    [InlineData(19, "19 players so far")]
    [InlineData(20, "20 players")]
    [InlineData(523, "523 players")]
    [Trait("Verifies", "BOARDS-001")]
    public void TheHeaderSaysWhenTheBoardsWereReadAndHowManyPlayersAreOnThem(int players, string expected)
    {
        var cut = Open(Board(LeaderboardKind.Pumbility, players), MixEnum.Rise);

        Assert.Equal("PIU Scores Leaderboards", cut.Find("h4").TextContent);
        Assert.Equal($"Last Updated · {ReadAt.ToLocalTime():g} · {expected}", cut.Find(".olb-subtitle").TextContent);
        var page = Assert.Single(cut.FindAll(".olb-section-nav a"));
        Assert.Equal((Path, "Rankings", "page"),
            (page.GetAttribute("href"), page.TextContent.Trim(), page.GetAttribute("aria-current")));
        Assert.Contains("mud-button-filled", page.ClassName);
        Assert.Equal("Rankings", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.Pumbility, "PUMBILITY · All", "Your best 50 charts, added up.")]
    [InlineData(MixEnum.Phoenix, LeaderboardKind.SinglesPumbility, "PUMBILITY · Singles", "Your best 50 singles, added up.")]
    [InlineData(MixEnum.RiseArcade, LeaderboardKind.DoublesPumbility, "PUMBILITY · Doubles", "Your best 50 doubles, added up.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.DoublesPumbility, "PUMBILITY · H. Doubles", "Your best 50 half-doubles, added up.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.Completion, "Completion",
        "Every chart you've passed, singles and doubles, added up at its PUMBILITY.")]
    [InlineData(MixEnum.XX, LeaderboardKind.NetScore, "Net Score", "Every score you've recorded, added up.")]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-012")]
    public void EachBoardIsNamedAndSaysWhatItAddsUp(MixEnum mix, LeaderboardKind board, string title, string line)
    {
        var cut = Open(Board(board, 30), mix);

        Assert.Equal($"{mix.GetName()} · {title}", cut.Find(".sbd-eyebrow").TextContent);
        Assert.Equal(line, cut.Find(".lb-say").TextContent);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    public void TheBoardsAndThePoolsAreLinksThatKeepTheCrowdAndDropTheSearch()
    {
        SignIn();

        var cut = Open(Board(LeaderboardKind.SinglesPumbility, 30) with { Filter = new LeaderboardFilter(LeaderboardCrowd.Rivals) },
            MixEnum.Rise, "?t=sng&who=rivals&find=neon&page=2");

        var groups = cut.FindAll(".lb-seg");
        Assert.Equal(new[] { ("PUMBILITY", Path + "?who=rivals", "true"), ("Completion", Path + "?b=comp&who=rivals", null) },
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

        Assert.Equal(new[] { "#", "Player", "Playstyle", "Charts", "Comp Lv", "PUMBILITY", "" }, Texts(cut.Find(".olb-grid-head").Children));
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

        Assert.Equal(new[] { "#", "Player", "Playstyle", "Charts", "Average", "Total", "" }, Texts(cut.Find(".olb-grid-head").Children));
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
        var figures = new PlayerFigures { Legacy = new LegacyScoreTotals(Guid.NewGuid(), 12_345_678, 9, 9, 9, 4, 3, 2, 1) };
        var row = Row(1, "PlayerTen", 12_345_678, figures);

        var cut = Open(Board(LeaderboardKind.NetScore, 30, row), MixEnum.XX);

        Assert.Equal(new[] { "#", "Player", "SSS / SS / S / A", "Net Score", "" }, Texts(cut.Find(".olb-grid-head").Children));
        Assert.Equal(new[] { "4 / 3 / 2 / 1", "12,345,678" }, Cells(cut.Find(".olb-grid-row")));
        Assert.Equal(row.Player.Id.ToString(), cut.Find("[data-open-row]").GetAttribute("data-open-row"));
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, new[] { "olb-hide-phone", "olb-hide-narrow", "olb-hide-phone", "" }, 4, 3)]
    [InlineData(LeaderboardKind.Completion, new[] { "olb-hide-phone", "olb-hide-phone", "olb-hide-narrow", "" }, 4, 3)]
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

    [Theory]
    [InlineData(MixEnum.Rise, LeaderboardKind.DoublesPumbility, "You haven't scored a half-double yet.")]
    [InlineData(MixEnum.Rise, LeaderboardKind.SinglesPumbility, "You're not on this board yet.")]
    [InlineData(MixEnum.Phoenix2, LeaderboardKind.DoublesPumbility, "You're not on this board yet.")]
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
        Assert.Equal(new[] { "You", "Both", "Your Communities" }, Texts(cut.Find(".mom-legend").Children));
    }

    [Theory]
    [InlineData(1, LeaderboardCrowd.Everyone, "1 player so far")]
    [InlineData(13, LeaderboardCrowd.Everyone, "13 players so far")]
    [InlineData(20, LeaderboardCrowd.Everyone, "20 players")]
    [InlineData(50, LeaderboardCrowd.Everyone, "50 players")]
    [InlineData(51, LeaderboardCrowd.Everyone, "51 players · 50 per page")]
    [InlineData(7, LeaderboardCrowd.Rivals, "7 players")]
    [InlineData(1, LeaderboardCrowd.Rivals, "1 player")]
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
    [Trait("Verifies", "BOARDS-010")]
    public void APumbilityRowCarriesAButtonAndACompletionRowDoesNot(LeaderboardKind board, bool opens)
    {
        var cut = Open(Board(board, 30, Row(1, "PlayerTen", 900)));

        Assert.Equal(opens ? 1 : 0, cut.FindAll("button[data-open-row][aria-expanded=false][aria-label='Top charts']").Count);
    }
}
