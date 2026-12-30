using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BoardTests : ComponentTestBase
{
    private static readonly Column<SampleEntry>[] Pumbility = [new("PUMBILITY", entry => entry.Pumbility.ToString("N2"))];

    private static readonly SampleEntry You = SampleRanking.Nightjar;

    public BoardTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-018")]
    public void ALineOfWordsStandsAtItsPlaceAndIsNoPlayer()
    {
        var four = SampleRanking.All.Take(4).ToArray();
        var board = Board(four, p => p.Add(b => b.Find, (_, _) => Task.FromResult<IReadOnlyList<Found<SampleEntry>>>([])).Add(b => b.Between, above => above == 2 ? b => b.AddContent(0, "You aren’t here for them") : _ => { }));

        Assert.Equal(["1", "2", "You aren’t here for them", "3", "4"], board.FindAll(".piu-board > li:not(.head)").Select(row => (row.QuerySelector(".place") ?? row).TextContent.Trim()));
        Assert.Equal("4 players", board.Find(".count").TextContent);
        Assert.Null(board.Find(".says").GetAttribute("aria-hidden"));
    }

    [Theory]
    [InlineData(1, "1 player")]
    [InlineData(2, "2 players")]
    public void ItsHeadCountsOnePlayerAsOne(int players, string says) =>
        Assert.Equal(says, Board(SampleRanking.All.Take(players).ToArray(), p => p.Add(b => b.Find, (_, _) => Task.FromResult<IReadOnlyList<Found<SampleEntry>>>([]))).Find(".count").TextContent);

    [Theory]
    [Trait("Verifies", "GAMELIB-018")]
    [InlineData(0, "You aren’t here for them, 1, 2")]
    [InlineData(2, "1, 2, You aren’t here for them")]
    public void ItCanStandOverTheFirstRowAndUnderTheLast(int at, string rows)
    {
        var board = Board(SampleRanking.All.Take(2).ToArray(), p => p.Add(b => b.Between, above => above == at ? b => b.AddContent(0, "You aren’t here for them") : _ => { }));

        Assert.Equal(rows, string.Join(", ", board.FindAll(".piu-board > li:not(.head)").Select(row => (row.QuerySelector(".place") ?? row).TextContent.Trim())));
    }

    [Theory]
    [InlineData("page")]
    [InlineData("card")]
    [InlineData("nobody")]
    [InlineData("waits")]
    public void ABoardWithoutALineOfWordsIsDrawnAsItWasBeforeThereWereAny(string which)
    {
        var three = SampleRanking.All.Take(3).ToArray();
        var board = which switch
        {
            "page" => Board(three, p => p.Add(b => b.You, You).Add(b => b.PageHref, page => $"?page={page}").Add(b => b.Gap, "2.35 to #753")),
            "card" => Board(three, p => p.Add(b => b.You, You).Add(b => b.Top, 3).Add(b => b.PageHref, page => $"?page={page}")),
            "nobody" => Board([]),
            _ => Board([], p => p.Add(b => b.Load, Load.First))
        };

        Assert.Equal(File.ReadAllText(Path.Combine("Goldens", "Library", $"board-{which}.html")), board.Markup);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public void YourRowIsHeldUntilYourRealOneIsThereAndGoesToThePageWithYourPlace()
    {
        var board = Page(1);
        var held = board.Find(".row.pinned");

        Assert.Equal(("754", "NIGHTJAR", "you"), (held.QuerySelector(".place")!.TextContent.Trim(), held.QuerySelector(".piu-player > .name")!.TextContent, held.GetAttribute("data-mark")));
        Assert.Equal(("2.35 to #753", "?page=16"), (held.QuerySelector(".under > span")!.TextContent, held.QuerySelector("a.go")!.GetAttribute("href")));

        var there = Page(16);
        Assert.Empty(there.FindAll(".pinned"));
        Assert.Equal("754", there.Find("[data-mark=you] > .place").TextContent.Trim());
        Assert.True(there.Find(".piu-board").HasAttribute("data-holds"));
    }

    [Theory]
    [InlineData(1, "Down")]
    [InlineData(20, "Up")]
    [Trait("Verifies", "GAMELIB-007")]
    public void TheArrowPointsToWhereYouAre(int page, string way)
    {
        var arrow = Page(page).Find(".pinned .go svg").InnerHtml;

        Assert.Equal(RenderComponent<Icon>(p => p.Add(i => i.Name, Enum.Parse<IconName>(way))).Find("svg").InnerHtml, arrow);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public void WhenYouAreNotOnItYourRowSaysWhatItTakes()
    {
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, SampleRanking.All.Take(4).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.You, You with { Place = null }).Add(b => b.Count, 300)
            .Add(b => b.PageHref, page => $"?page={page}").Add(b => b.Gap, "990,807 gets you on it"));
        var held = board.Find(".pinned");

        Assert.Equal(("–", "990,807 gets you on it"), (held.QuerySelector(".place")!.TextContent.Trim(), held.QuerySelector(".under")!.TextContent.Trim()));
        Assert.Empty(held.QuerySelectorAll(".go"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public void EqualScoresShareAPlaceAndTheNextOneSkipsAsMany()
    {
        SampleEntry[] tied = [SampleEntry.With(SamplePlayers.Zeromiss, 1, 1_000_000), SampleEntry.With(SamplePlayers.Rocio, 2, 982_276), SampleEntry.With(SamplePlayers.Nightjar, 2, 982_276), SampleEntry.With(SamplePlayers.Haneul, 4, 982_063)];
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, tied).Add(b => b.Columns, [new Column<SampleEntry>("Score", entry => entry.Score)]).Add(b => b.You, tied[2]).Add(b => b.Count, 4));

        Assert.Equal(["1", "2", "2", "4"], board.FindAll(".row > .place").Select(place => place.TextContent.Trim()));
        Assert.Empty(board.FindAll(".pinned"));
    }

    [Theory]
    [InlineData(1, 60, 2)]
    [InlineData(3, 60, 2)]
    [InlineData(1, 1, 2)]
    [Trait("Verifies", "GAMELIB-007")]
    public void AlsoWhenPeopleWithYourPlaceFillAWholePageItGoesToTheOneWithYou(int page, int yours, int goesTo)
    {
        SampleEntry[] rows = page == 1 && yours == 1 ? Tied(1, 50) : page == 1 ? Tied(1, 50) : Tied(101, 50);
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.You, You with { Place = yours }).Add(b => b.Count, 200).Add(b => b.Page, page).Add(b => b.PageHref, to => $"?page={to}"));

        Assert.Equal($"?page={goesTo}", board.Find(".pinned .go").GetAttribute("href"));

        static SampleEntry[] Tied(int place, int count) => SampleRanking.All.Where(entry => entry.Player != SamplePlayers.Nightjar).Take(count).Select(entry => entry with { Place = place }).ToArray();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public async Task ARowThatSaysWhichOneItIsIsFoundInOnePressHoweverManyShareItsPlace()
    {
        var (you, jonas) = (You with { Place = 1, Row = 111 }, SampleRanking.Of(SamplePlayers.Jonas) with { Place = 1, Row = 60 });
        var first = SampleRanking.All.Take(50).Select(entry => entry with { Place = 1 }).ToArray();
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, first).Add(b => b.Columns, Pumbility).Add(b => b.You, you).Add(b => b.Count, 220).Add(b => b.PageHref, page => $"?page={page}")
            .Add(b => b.Find, (_, _) => Task.FromResult<IReadOnlyList<Found<SampleEntry>>>([new Found<SampleEntry>(jonas, FoundKind.Player, "Jonas")])));

        Assert.Equal("?page=3", board.Find(".pinned .go").GetAttribute("href"));
        await board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = "jonas" });
        Assert.Equal("?page=2", board.Find(".row .go").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-008")]
    public void ItTurnsFiftyAtATimeAndAnOldLinkGetsTheLastPage()
    {
        Assert.Equal("51 to 100 of 754", Page(2, 754).Find(".piu-pager > .of").TextContent);
        Assert.Equal("16", Page(40, 754).Find(".piu-pager [aria-current=page]").TextContent);
        Assert.Empty(Page(1, 50).FindAll(".piu-pager"));
        Assert.Equal("PUMBILITY, page 2", Page(2, 754).Find(".piu-board").GetAttribute("aria-label"));
    }

    [Fact]
    public void ItDecidesWhoIsMarkedAndTheKeyHasOnlyTheSignsThatAreThere()
    {
        SampleEntry[] rows = [With(SamplePlayers.Twistr, PlayerMark.Rival), With(SamplePlayers.Mateo, PlayerMark.None), With(SamplePlayers.Nightjar, PlayerMark.Community)];
        var board = Whole(rows);

        Assert.Equal(["rival", null, "you"], board.FindAll(".row").Select(row => row.GetAttribute("data-mark")));
        Assert.Equal(["Rival"], board.FindAll(".piu-marks > span").Select(sign => sign.TextContent));
    }

    [Fact]
    public void WhereEveryoneIsInYourCommunitiesTheSignIsLeftOut()
    {
        var board = Whole([With(SamplePlayers.Luzia, PlayerMark.Community), With(SamplePlayers.Brackets, PlayerMark.Both), With(SamplePlayers.Nightjar, PlayerMark.None)]);

        Assert.Equal([null, "rival", "you"], board.FindAll(".row").Select(row => row.GetAttribute("data-mark")));
        Assert.Equal(["Rival"], board.FindAll(".piu-marks > span").Select(sign => sign.TextContent));
    }

    [Fact]
    public void AWidgetHasTheFirstFewHowManyAreBetweenAndYou()
    {
        var widget = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, SampleRanking.All.Take(3).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.You, You).Add(b => b.Top, 3).Add(b => b.Count, 3018).Add(b => b.PageHref, page => $"/Rankings?page={page}"));

        Assert.Equal(["1", "2", "3", "754"], widget.FindAll(".row > .place").Select(place => place.TextContent.Trim()));
        Assert.Equal(("750 more", "See all 3,018", "/Rankings?page=1"), (widget.Find(".gap").TextContent, widget.Find("a.all").TextContent.Trim(), widget.Find("a.all").GetAttribute("href")));
        Assert.Empty(widget.FindAll(".pinned, .piu-pager"));
    }

    [Theory]
    [InlineData("3 more", 7, 1, 2, 3)]
    [InlineData(null, 4, 1, 1, 1)]
    [InlineData("3 more", 7, 1, 1, 1)]
    [InlineData(null, 4, 1, 2, 2)]
    [InlineData("28 more", null, 1, 1, 1)]
    public void WhoIsBetweenIsCountedAlsoWhereTheLastOnesShareAPlace(string? says, int? yours, params int[] places)
    {
        var rows = places.Select((place, at) => SampleRanking.All[at] with { Place = place }).ToArray();
        var widget = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.You, You with { Place = yours }).Add(b => b.Top, 3).Add(b => b.Count, 31));

        Assert.Equal(says == null ? [] : [says], widget.FindAll(".gap").Select(gap => gap.TextContent.Trim()));
    }

    [Fact]
    public void SharingFirstPlaceWithMoreThanAWidgetShowsItCountsTheRowsBetween()
    {
        var rows = SampleRanking.All.Take(3).Select(entry => entry with { Place = 1 }).ToArray();
        var widget = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.You, You with { Place = 1, Row = 111 }).Add(b => b.Top, 3).Add(b => b.Count, 220));

        Assert.Equal("107 more", widget.Find(".gap").TextContent.Trim());
    }

    [Fact]
    public void AShortBoardIsShownWhole()
    {
        var rows = SampleRanking.All.Take(7).ToArray();
        var widget = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.You, rows[4]).Add(b => b.Top, 3).Add(b => b.Count, 7).Add(b => b.PageHref, page => $"?page={page}"));

        Assert.Equal(7, widget.FindAll(".row").Count);
        Assert.Empty(widget.FindAll(".gap, a.all"));
    }

    [Fact]
    public async Task WhoIsFoundGoesToTheirPageAndPressingThemEndsTheSearch()
    {
        var board = Page(1, 3018, words => SampleRanking.All.Where(entry => entry.Player.Name.Contains(words, StringComparison.OrdinalIgnoreCase)));

        Assert.Null(board.Find(".piu-boardbox").GetAttribute("data-found"));
        await board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = " jonas " });
        Assert.Equal(("1 found", "?page=25", "jonas"), (board.Find(".top > .count").TextContent, board.Find(".row .go").GetAttribute("href"), board.Find(".piu-boardbox").GetAttribute("data-found")));
        Assert.Empty(board.FindAll(".pinned, .piu-pager"));

        await board.Find(".row .go").ClickAsync(new MouseEventArgs());
        Assert.Equal((50, "", 1), (board.FindAll(".row:not(.pinned)").Count, board.Find(".top input").GetAttribute("value") ?? "", board.FindAll(".pinned").Count));
        Assert.Null(board.Find(".piu-boardbox").GetAttribute("data-found"));
    }

    [Fact]
    public async Task UntilTheNextAnswerIsThereItSaysWhichWordsTheRowsAreFor()
    {
        var second = new TaskCompletionSource<IReadOnlyList<Found<SampleEntry>>>();
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, SampleRanking.All.Take(50).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.Count, 3018)
            .Add(b => b.Find, (words, _) => words == "m" ? Task.FromResult<IReadOnlyList<Found<SampleEntry>>>([]) : second.Task));

        await board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = "m" });
        var typed = board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = "mateo" });
        Assert.Equal(("m", "true"), (board.Find(".piu-boardbox").GetAttribute("data-found"), board.Find(".piu-boardbox").GetAttribute("aria-busy")));

        second.SetResult([]);
        await typed;
        Assert.Equal(("mateo", null), (board.Find(".piu-boardbox").GetAttribute("data-found"), board.Find(".piu-boardbox").GetAttribute("aria-busy")));
    }

    [Fact]
    public async Task NobodyByThatNameSaysTheName()
    {
        var board = Page(1, 3018, _ => []);

        await board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = " murlok " });

        Assert.Equal(("No one here is called “murlok”.", "Nobody found"), (board.Find(".none").TextContent, board.Find("[role=status]").TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void OnItsWayItHasTenGreyRowsAndNeverSaysThatItIsEmpty()
    {
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, []).Add(b => b.Columns, Pumbility).Add(b => b.Load, Load.First).Add(b => b.Empty, "Nobody here has played this yet."));

        Assert.Equal((10, "true"), (board.FindAll(".row").Count, board.Find(".piu-boardbox").GetAttribute("aria-busy")));
        Assert.DoesNotContain("Nobody", board.Markup);
        board.SetParametersAndRender(p => p.Add(b => b.Load, Load.Ready));
        Assert.Equal("Nobody here has played this yet.", board.Find(".none").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void ItWaitsForItsRowsAlsoWhenItKnowsYouAndExplainsThePlaystyles()
    {
        Column<SampleEntry>[] columns = [new("Playstyle", entry => builder =>
        {
            builder.OpenComponent<PlaystyleTag>(0);
            builder.AddComponentParameter(1, nameof(PlaystyleTag.Playstyle), entry.Playstyle);
            builder.CloseComponent();
        }) { Drop = 1 }, Pumbility[0]];

        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, []).Add(b => b.Columns, columns).Add(b => b.You, You).Add(b => b.Load, Load.First));

        Assert.Equal((10, 1), (board.FindAll(".row").Count, board.FindAll(".head .piu-help-mark").Count));
    }

    [Fact]
    public void WithSomethingUnderEveryRowOpensByItself()
    {
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, SampleRanking.All.Take(2).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.Count, 2).Add(b => b.Under, entry => $"<b>{entry.Average}</b>"));

        Assert.All(board.FindAll(".row"), row =>
        {
            var (by, more) = (row.QuerySelector(".open")!, row.QuerySelector(".more")!);
            Assert.Equal(("false", more.Id, true), (by.GetAttribute("aria-expanded"), by.GetAttribute("aria-controls"), more.HasAttribute("hidden")));
        });
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public async Task WithoutAddressesItsPagesAndTheWayToSomebodyArePressed()
    {
        var turned = new List<int>();
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, SampleRanking.All.Take(50).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.You, You).Add(b => b.Count, 3018).Add(b => b.PageChanged, turned.Add)
            .Add(b => b.Find, (_, _) => Task.FromResult<IReadOnlyList<Found<SampleEntry>>>([new(SampleRanking.All[120], FoundKind.Player, SampleRanking.All[120].Player.Name)])));

        Assert.Empty(board.FindAll(".piu-pager a, .pinned a.go"));
        await board.Find(".pinned button.go").ClickAsync(new MouseEventArgs());
        await board.Find(".top input").ChangeAsync(new ChangeEventArgs { Value = SampleRanking.All[120].Player.Name });
        await board.Find("button.go[data-way-to]").ClickAsync(new MouseEventArgs());

        Assert.Equal([(You.Place!.Value - 1) / 50 + 1, 3], turned);
        Assert.Empty(board.FindAll("button.go[data-way-to]"));
    }

    private static SampleEntry With(PlayerCard player, PlayerMark mark) => SampleRanking.Of(player) with { Mark = mark };

    private IRenderedComponent<Board<SampleEntry>> Whole(SampleEntry[] rows) => RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.You, You).Add(b => b.Count, rows.Length));

    private IRenderedComponent<Board<SampleEntry>> Page(int page, int count = 3018, Func<string, IEnumerable<SampleEntry>>? find = null) => RenderComponent<Board<SampleEntry>>(p =>
    {
        p.Add(b => b.Rows, SampleRanking.All.Take(count).Skip((page - 1) * 50).Take(50).ToArray()).Add(b => b.Columns, Pumbility).Add(b => b.You, You).Add(b => b.Count, count).Add(b => b.Page, page).Add(b => b.PageHref, to => $"?page={to}")
            .Add(b => b.Gap, "2.35 to #753").AddUnmatched("aria-label", "PUMBILITY");
        if (find != null) p.Add(b => b.Find, (words, _) => Task.FromResult<IReadOnlyList<Found<SampleEntry>>>(find(words).Select(entry => new Found<SampleEntry>(entry, FoundKind.Player, entry.Player.Name)).ToArray()));
    });

    private IRenderedComponent<Board<SampleEntry>> Board(IReadOnlyList<SampleEntry> rows, Action<ComponentParameterCollectionBuilder<Board<SampleEntry>>>? more = null) => RenderComponent<Board<SampleEntry>>(p =>
    {
        p.Add(b => b.Rows, rows).Add(b => b.Columns, Pumbility).Add(b => b.Count, rows.Count == 3 ? SampleRanking.All.Count : rows.Count).Add(b => b.Empty, "No rankings yet.");
        more?.Invoke(p);
    });
}
