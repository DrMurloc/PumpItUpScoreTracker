using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BarGraphTests : ComponentTestBase
{
    private static readonly Axis Charts = new() { Name = "Charts" };
    private static readonly GraphKey[] ByType = [new(Mark.Bar, "Singles", "chart-singles"), new(Mark.Split, "Doubles", "chart-doubles")];
    private static readonly GraphKey[] BySide = [new(Mark.Bar, "Behind", "graph-quiet"), new(Mark.Bar, "Ahead")];

    public BarGraphTests()
    {
        this.RenderStatic();
    }

    [Fact]
    public void EachBarIsAsHighAsItsAmountInItsOwnColorWithTheAmountOnIt()
    {
        var graph = Graph(Charts, new GraphBar("SSS", 5, "grade-sss"), new GraphBar("SS+", 10), new GraphBar("SS", 0));

        Assert.Equal(["--t:50%;--b:0%;--c:var(--grade-sss)", "--t:0%;--b:0%;--c:var(--mix-primary)", "--t:100%;--b:0%;--c:var(--mix-primary)"], graph.FindAll(".col").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(["5", "10", "0"], graph.FindAll(".col > .v").Select(amount => amount.TextContent));
        Assert.Equal([false, false, true], graph.FindAll(".col").Select(bar => bar.HasAttribute("data-none")));
        Assert.Equal(["SSS", "SS+", "SS"], graph.FindAll(".x > span").Select(word => word.TextContent));
        Assert.Empty(graph.FindAll(".y"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void ItsPartsStandInTheOrderOfTheKeyAndEachHasItsColumnInTheTable()
    {
        var card = Card(ByType, Charts, new GraphBar("21") { Name = "Level 21", Parts = [new(17, "chart-singles"), new(4, "chart-doubles")] }, new GraphBar("22") { Name = "Level 22", Parts = [new(8, "chart-singles")] });

        Assert.Equal([(true, "flex-grow:4;--c:var(--chart-doubles)"), (false, "flex-grow:17;--c:var(--chart-singles)")], card.FindAll(".col:first-child i > i").Select(part => (part.HasAttribute("data-split"), part.GetAttribute("style"))));
        Assert.Equal(["Level", "Singles", "Doubles", "All"], Heads(card));
        Assert.Equal(["Level 21 17 4 21", "Level 22 8 0 8"], Rows(card));
        Assert.Equal([("bar", "--c:var(--chart-singles)"), ("split", "--c:var(--chart-doubles)")], card.FindAll(".keys .mark").Select(mark => (mark.GetAttribute("data-look"), mark.GetAttribute("style"))));
        Assert.Equal("Level 22, Singles 8, Doubles 0", card.Find("[role=slider]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void APieceIsNamedByItsColorSoOneThatIsLeftOutTakesNobodysName()
    {
        var card = Card(ByType, Charts, new GraphBar("26") { Name = "Level 26", Parts = [new(1, "chart-singles"), new(2, "chart-doubles")] }, new GraphBar("28") { Name = "Level 28", Parts = [new(4, "chart-doubles"), new(5, "chart-singles")] },
            new GraphBar("25", 6, "chart-singles") { Name = "Level 25" }, new GraphBar("29") { Name = "Level 29" }, new GraphBar("27") { Name = "Level 27", Parts = [new(3, "chart-doubles")] });

        Assert.Equal(["Level 26 1 2 3", "Level 28 5 4 9", "Level 25 6 0 6", "Level 29 0 0 0", "Level 27 0 3 3"], Rows(card));
        Assert.Equal("Level 27, Singles 0, Doubles 3", card.Find("[role=slider]").GetAttribute("aria-valuetext"));
        Assert.Equal("Level 27Singles 0Doubles 3", card.Find(".read").TextContent);
        Assert.Equal([("Singles", "--c:var(--chart-singles)"), ("Doubles", "--c:var(--chart-doubles)")], card.FindAll(".keys > *").Select(key => (key.TextContent, key.QuerySelector(".mark")!.GetAttribute("style"))));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void APieceWithoutAKeyIsCalledOtherAndWhatIsStillOpenOnlyCounts()
    {
        var other = Card(ByType, Charts, new GraphBar("22") { Parts = [new(2, "chart-coop"), new(8, "chart-singles"), new(0, "chart-halves")] });
        GraphBar open = new("23") { Parts = [new(4, "chart-singles"), new(6)] };

        Assert.Equal(["Level", "Singles", "Doubles", "Other", "All"], Heads(other));
        Assert.Equal(["22 8 0 2 10"], Rows(other));
        Assert.Equal(("Other", "--c:var(--chart-coop)"), (other.Find(".keys > :last-child").TextContent, other.Find(".keys > :last-child .mark").GetAttribute("style")));
        Assert.Equal(["23 4 0 10"], Rows(Card(ByType, Charts, open)));
        Assert.Equal(["23 4 6 10"], Rows(Card([new(Mark.Bar, "Singles", "chart-singles"), new(Mark.Bar, "Not passed", "fill-3")], Charts, open)));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void OneKeyIsReadWithItsNameAndTheSumWithEverythingThatIsSaidOfIt()
    {
        GraphKey[] passed = [new(Mark.Bar, "Passed", "grade-s")];
        var card = Card(passed, Charts, new GraphBar("21") { Parts = [new(8, "grade-s"), new(4)], AmountWords = "8 of 12" }, new GraphBar("22") { Parts = [new(5, "grade-s")], AtLeast = true });

        Assert.Equal(["21 8 8 of 12", "22 5 5 or more"], Rows(card));
        Assert.Equal(("22Passed 5", "22, Passed 5"), (card.Find(".read").TextContent, card.Find("[role=slider]").GetAttribute("aria-valuetext")));
    }

    [Theory]
    [InlineData(null, 340d)]
    [InlineData(340d, null)]
    [Trait("Verifies", "LIB-024")]
    public void BarsCutInPiecesStartAtZeroOrSaySo(double? from, double? startsAt)
    {
        var problem = Assert.Throws<InvalidOperationException>(() => RenderComponent<BarGraph>(p => p.Add(b => b.Label, "Your top 50").Add(b => b.BarHead, "Level").Add(b => b.YAxis, new Axis(from)).Add(b => b.StartsAt, startsAt)
            .Add(b => b.Bars, [new("21") { Parts = [new(300, "chart-singles"), new(60, "chart-doubles")] }])));

        Assert.Contains("start at zero", problem.Message);
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void ItsKeyTakesNoPieceAwayBecauseTheOthersWouldGrow()
    {
        var card = Card(ByType.Select(key => key with { On = true }).ToArray(), Charts, new GraphBar("25") { Parts = [new(4, "chart-singles"), new(6, "chart-doubles")] });

        Assert.Equal([("Singles", "span"), ("Doubles", "span")], card.FindAll(".keys > *").Select(key => (key.TextContent, key.LocalName)));
    }

    [Theory]
    [InlineData(false, 900_000)]
    [InlineData(true, 900_000)]
    [InlineData(false, 920_000)]
    [InlineData(true, 920_000)]
    [Trait("Verifies", "LIB-024")]
    public void AnAxisThatBeginsAboveZeroTearsTheFootAndTheCardSaysWhereTheBarsStart(bool isLying, double from)
    {
        var card = Card(isLying, [], new Axis(from, 1_000_000), [new("S20", 990_000), new("S21", 910_000), new("S22", 0)]);

        Assert.Equal("Bars start at 900,000", card.Find(".cut").TextContent);
        Assert.Single(card.FindAll(".break"));
        Assert.Equal([90d, 10d, 0d], card.FindAll(isLying ? ".fill" : ".col").Select(bar => 100 - Percent.Of(bar, isLying ? "--r" : "--t")));
        Assert.All(card.FindAll(isLying ? ".fill" : ".col"), bar => Assert.Equal(0, Percent.Of(bar, isLying ? "--l" : "--b")));
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(3)]
    [Trait("Verifies", "LIB-024")]
    public void WhereANumberNeedsTheZeroTheyStartThereAfterAll(double lowest)
    {
        var card = Card([], new Axis(80, 100), new GraphBar("S20", 95), new GraphBar("S21", lowest));

        Assert.Empty(card.FindAll(".cut, .break"));
        Assert.Equal(100 - Percent.Of(card.Find(".tick[data-base]"), "--y"), Percent.Of(card.FindAll(".col")[0], "--b"), 3);
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void BarsWithAStartOfTheirOwnKeepItAndOneWithoutBeginsWhereTheAxisDoes()
    {
        var card = Lying([], new Axis(20, 28), new GraphBar("S20", 24) { Start = 20 }, new GraphBar("S22", 30) { Start = 18 }, new GraphBar("S23", 24), new GraphBar("S24"));

        Assert.Empty(card.FindAll(".cut, .break"));
        Assert.Equal([(16.667, 50), (0, 0), (0, 50), (0, 100)], card.FindAll(".fill").Select(bar => (Percent.Of(bar, "--l"), Percent.Of(bar, "--r"))));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void BarsOnAnAxisThatIsTurnedOverSaySo()
    {
        Assert.Contains("turned over", Assert.Throws<InvalidOperationException>(() => Card([], new Axis(740, 820) { Write = Written.Place, Flip = true }, new GraphBar("S1", 809), new GraphBar("S2", 754))).Message);
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void ABarPastTheEndOfItsAxisMakesTheAxisLonger()
    {
        var card = Card([], new Axis(0, 100), new GraphBar("20", 125), new GraphBar("21", 50));

        Assert.Equal([0d, 60d], card.FindAll(".col").Select(bar => Percent.Of(bar, "--t")));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void TwoKeysOfOneColorAreAnErrorAndNotAGuess()
    {
        Assert.Contains("“Singles” and “Doubles”", Assert.Throws<InvalidOperationException>(() => Card([new(Mark.Bar, "Singles"), new(Mark.Split, "Doubles")], Charts, new GraphBar("22") { Parts = [new(8, "chart-singles")] })).Message);
    }

    [Fact]
    public void WhereEveryBarIsAsHighTheTableDoesNotSaySoOnEveryRow()
    {
        var card = Card([new(Mark.Bar, "970,000", "grade-s"), new(Mark.Bar, "Under 970,000", "graph-quiet")], new Axis(0, 100) { Marks = [0, 50, 100] }, Of(40, 60), Of(30, 70), Of(20, 80));

        Assert.Equal(["Level", "970,000", "Under 970,000"], Heads(card));
        Assert.Equal(["0", "50", "100"], card.FindAll(".y > span").Select(mark => mark.TextContent));

        static GraphBar Of(double one, double other) => new($"{one}") { Parts = [new(one, "grade-s"), new(other, "graph-quiet")] };
    }

    [Fact]
    public void WhatIsStillOpenHasNoColorAndABarOfWhichAllIsPassedGlowsInTheColorOfItsLastPart()
    {
        var graph = Graph(Charts, new GraphBar("20") { Parts = [new(4, "grade-sss"), new(2, "grade-s")], Lamp = true }, new GraphBar("21") { Parts = [new(4, "grade-sss"), new(6)], AmountWords = "4 of 10" });

        Assert.Equal("--lamp:var(--grade-s)", graph.Find("[data-lamp]").GetAttribute("style"));
        Assert.Contains("--c:var(--fill-3)", graph.Find(".col:last-child i > i").GetAttribute("style"));
    }

    [Theory]
    [InlineData(24, "split", false)]
    [InlineData(25, "cap", true)]
    public void AThinDoubleHasACapInTheKeyAsInTheGraph(int bars, string mark, bool areMany)
    {
        var card = Card([new(Mark.Bar, "Singles", "chart-singles"), new(Mark.Split, "Doubles", "chart-doubles")], new Axis { Write = Written.Cents, Name = "PUMBILITY" }, Enumerable.Range(1, bars).Select(place => new GraphBar($"{place}", 350 + place, place % 2 == 0 ? "chart-doubles" : "chart-singles")).ToArray());

        Assert.Equal(mark, card.FindAll(".keys .mark")[1].GetAttribute("data-look"));
        Assert.Equal((areMany, bars / 2), (card.Find(".piu-graph").HasAttribute("data-many"), card.FindAll(".fill[data-split]").Count));
        Assert.Equal(["Level", "PUMBILITY"], Heads(card));
    }

    [Fact]
    public void BarsThatDoNotStartAtZeroAreTornAndTheCardSaysWhereTheyStart()
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Your top 50").AddChildContent<BarGraph>(g => g.Add(b => b.Label, "Your top 50").Add(b => b.BarHead, "Chart").Add(b => b.YAxis, new Axis { Write = Written.Cents, Name = "PUMBILITY" })
            .Add(b => b.StartsAt, 340).Add(b => b.Threshold, new GraphMark(350, "Your last")).Add(b => b.Bars, [new("1", 360), new("2", 350)])));

        Assert.Equal(["--t:0%;--b:0%;--c:var(--mix-primary)", "--t:50%;--b:0%;--c:var(--mix-primary)"], card.FindAll(".col").Select(bar => bar.GetAttribute("style")));
        Assert.Equal("Bars start at 340", card.Find(".cut").TextContent);
        Assert.Single(card.FindAll(".plot > .break"));
        Assert.Equal(("Your last", "right"), (card.Find(".across").TextContent, card.Find(".across").GetAttribute("data-side")));
        Assert.Equal(["1 360.00", "2 350.00"], Rows(card));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void LyingDownItGoesBothWaysFromTheMiddle()
    {
        var card = Lying(BySide, Charts, new GraphBar("Runs") { Parts = [new(-3, "graph-quiet"), new(12, "mix-primary")] }, new GraphBar("Drills") { Parts = [new(-6, "graph-quiet")] });

        Assert.Equal(["Level", "Behind", "Ahead"], Heads(card));
        Assert.Equal(["Runs 3 12", "Drills 6 0"], Rows(card));
        Assert.Equal(["--l:16.667%;--r:66.667%;--c:var(--graph-quiet)", "--l:33.333%;--r:0%;--c:var(--mix-primary)"], card.FindAll(".row:has(.name):nth-child(2) .fill").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(["3", "12", "6", "0"], card.FindAll(".track > .v").Select(amount => amount.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void BothWaysASideHasTheColorOfItsKeyAndAStraightBarCountsAsWell()
    {
        var card = Lying([new(Mark.Bar, "Lost", "judg-miss"), new(Mark.Bar, "Won", "chart-singles")], Charts, new GraphBar("TWISTR") { Parts = [new(4, "chart-singles")] }, new GraphBar("Luzia", 7, "chart-singles"), new GraphBar("Jonas") { Parts = [new(-1_200, "judg-miss")] });

        Assert.Equal(["TWISTR 0 4", "Luzia 0 7", "Jonas 1,200 0"], Rows(card));
        Assert.Equal(["0", "4", "0", "7", "1,200", "0"], card.FindAll(".track > .v").Select(amount => amount.TextContent));
        Assert.EndsWith("--c:var(--judg-miss)", card.FindAll(".fill[data-less]")[2].GetAttribute("style"));
        Assert.Equal("--ends:2.59rem", card.Find(".piu-graph").GetAttribute("style"));

        var alone = Lying([], Charts, new GraphBar("Runs") { Parts = [new(-3, "graph-quiet"), new(12, "mix-primary")] });
        Assert.Equal(["Runs -3 to 12"], Rows(alone));
    }

    [Theory]
    [InlineData(false, -3, 12)]
    [InlineData(true, -3, 12, 5)]
    [InlineData(true, -3, -2)]
    [Trait("Verifies", "LIB-024")]
    public void ABarThatCannotBeDrawnBothWaysSaysSo(bool isLying, params int[] amounts)
    {
        GraphBar bar = new("Runs") { Parts = amounts.Select(amount => new GraphPart(amount, "mix-primary")).ToArray() };

        Assert.Contains("one piece to each side", Assert.Throws<InvalidOperationException>(() => Card(isLying, [], Charts, [bar])).Message);
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void AStandingBarWithoutWordsDoesNotTakeThoseOfTheOneBeforeIt()
    {
        var card = Card([], Charts, new GraphBar("1", 9), new GraphBar("", 7), new GraphBar("", 5) { Name = "The third" });

        Assert.Equal(["1 9", " 7", "The third 5"], Rows(card));
    }

    [Fact]
    public void TwoBarsToANameStandUnderEachOtherAndTheQuietOneIsThin()
    {
        var card = Lying([new(Mark.Bar, "Phoenix 2", "chart-singles"), new(Mark.Bar, "Phoenix", "graph-quiet")], new Axis(20, 28) { Write = Written.Level, Name = "From and to" },
            new GraphBar("S20", 24.5, "chart-singles") { Name = "S20 on Phoenix 2", Start = 20 }, new GraphBar("S20", 22.7, "graph-quiet") { Name = "S20 on Phoenix", Start = 20 }, new GraphBar("S21", 25.1, "chart-singles") { Name = "S21 on Phoenix 2", Start = 21 });

        Assert.Equal((2, 3), (card.FindAll(".row").Count, card.FindAll(".track").Count));
        Assert.Equal([false, true, false], card.FindAll(".track > .fill").Select(bar => bar.HasAttribute("data-thin")));
        Assert.Equal(["bar", "thin"], card.FindAll(".keys .mark").Select(mark => mark.GetAttribute("data-look")));
        Assert.Equal(["S20 on Phoenix 2 20.00 to 24.50", "S20 on Phoenix 20.00 to 22.70", "S21 on Phoenix 2 21.00 to 25.10"], Rows(card));
        Assert.Equal(3, card.FindAll("[data-stop]").Count);
    }

    [Fact]
    public void SpansOfOneNameThatDoNotOverlapStandInOneRow()
    {
        var card = Lying([], new Axis(0, 3600) { Write = Written.Time, Marks = [new(0, "0:00"), new(1800, "0:30"), new(3600, "1:00")] },
            new GraphBar("You", 102) { Start = 0, Name = "Your chart 1" }, new GraphBar("You", 292) { Start = 161, Name = "Your chart 2" }, new GraphBar("TWISTR", 117, "graph-quiet") { Start = 0, Name = "TWISTR’s chart 1" });

        Assert.Equal([2, 1], card.FindAll(".track").Select(track => track.QuerySelectorAll(".fill[data-stop]").Length));
        Assert.Equal(["Your chart 1 0:00 to 1:42", "Your chart 2 2:41 to 4:52", "TWISTR’s chart 1 0:00 to 1:57"], Rows(card));
        Assert.Equal(["0:00", "0:30", "1:00"], card.FindAll(".x > span").Select(mark => mark.TextContent));
        Assert.True(card.Find(".piu-graph").HasAttribute("data-blocks"));
    }

    [Fact]
    public void ABarWithoutWordsOrAPictureBelongsToTheOneAboveIt()
    {
        RenderFragment bubble = builder => builder.AddMarkupContent(0, "<img alt='Single 20'>");
        var card = Lying([], new Axis(20, 28), new GraphBar("", 24.5) { Start = 20, Picture = bubble, Name = "S20 now" }, new GraphBar("", 22.7) { Start = 20, Name = "S20 before" }, new GraphBar("", 25.1) { Start = 21, Picture = bubble, Name = "S21 now" });

        Assert.Equal([2, 1], card.FindAll(".row").Select(row => row.QuerySelectorAll(".track").Length));
        Assert.Empty(card.FindAll(".name > span"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void LikelyMoreIsAnOpenEndTooFewToGoByIsFaintAndTheTableSaysBoth()
    {
        var card = Lying([new(Mark.Open, "Likely more"), new(Mark.Faint, "Few players")], new Axis { Name = "Of 100 players" }, new GraphBar("DIAMOND", 34), new GraphBar("ALEXANDRITE", 23) { AtLeast = true }, new GraphBar("ABYSS ABSOLUTE", 14) { AtLeast = true, Off = true });

        Assert.Equal(["DIAMOND 34", "ALEXANDRITE 23 or more", "ABYSS ABSOLUTE, few players 14 or more"], Rows(card));
        Assert.Equal(["open", "faint"], card.FindAll(".keys .mark").Select(mark => mark.GetAttribute("data-look")));
        Assert.Equal((2, 1), (card.FindAll(".fill[data-more]").Count, card.FindAll(".fill[data-off]").Count));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public async Task ABarThatDoesSomethingIsAButtonWithItsNumbersForAName()
    {
        this.RenderInteractive();
        var picked = "";
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "By level").Add(c => c.Keys, ByType).AddChildContent<BarGraph>(g => g.Add(b => b.Label, "By level").Add(b => b.BarHead, "Level").Add(b => b.YAxis, Charts)
            .Add(b => b.Bars, [new("22") { Name = "Level 22", Parts = [new(8, "chart-singles"), new(4, "chart-doubles")] }, new("23") { Name = "Level 23", Picked = true, Parts = [new(0, "chart-singles"), new(6, "chart-doubles")] }]).Add(b => b.OnPick, level => picked = level)));
        var bars = card.FindAll("button.col");

        Assert.Equal(["Level 22, Singles 8, Doubles 4", "Level 23, Singles 0, Doubles 6"], bars.Select(bar => bar.QuerySelector(".piu-hide")!.TextContent));
        Assert.Equal(["false", "true"], bars.Select(bar => bar.GetAttribute("aria-pressed")));
        Assert.All(card.FindAll(".col > .v"), amount => Assert.Equal("true", amount.GetAttribute("aria-hidden")));
        Assert.Equal("group", card.Find(".plot").GetAttribute("role"));

        await bars[0].ClickAsync(new MouseEventArgs());
        Assert.Equal("22", picked);
    }

    [Fact]
    public void ABarWithAnAddressIsALinkAlsoWithoutACard()
    {
        var graph = RenderComponent<BarGraph>(p => p.Add(b => b.Horizontal, true).Add(b => b.Label, "Played this week").Add(b => b.BarHead, "Player").Add(b => b.YAxis, Charts).Add(b => b.Bars, [new("Luzia", 64) { Href = "/Player/12" }, new("TWISTR", 41) { Href = "/Player/13" }]));

        Assert.Equal([("/Player/12", "Luzia, 64"), ("/Player/13", "TWISTR, 41")], graph.FindAll("a.row").Select(row => (row.GetAttribute("href"), row.QuerySelector(".piu-hide")!.TextContent)));
        Assert.Equal(("group", null), (graph.Find(".plot").GetAttribute("role"), graph.Find(".plot").GetAttribute("tabindex")));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void ARowOfTwoBarsThatCanBePressedIsReadWithBothNumbers()
    {
        var graph = RenderComponent<BarGraph>(p => p.Add(b => b.Horizontal, true).Add(b => b.Label, "How far an SSS+ reaches").Add(b => b.BarHead, "Chart").Add(b => b.YAxis, new Axis(20, 28))
            .Add(b => b.Bars, [new("S20", 24, "chart-singles") { Name = "S20 on Phoenix 2", Href = "/Charts" }, new("", 22, "graph-quiet") { Name = "S20 on Phoenix" }]));

        Assert.Equal("S20 on Phoenix 2, 24, S20 on Phoenix, 22", Assert.Single(graph.FindAll("a.row")).QuerySelector(".piu-hide")!.TextContent);
    }

    [Fact]
    public void WithRoomForNoAmountsThereIsAScale()
    {
        var graph = Graph(Charts, Enumerable.Range(1, 30).Select(day => new GraphBar($"{day}", 1_000 * day)).ToArray());

        Assert.Empty(graph.FindAll(".col > .v"));
        Assert.Equal(["0", "10,000", "20,000", "30,000"], graph.FindAll(".y > span").Select(mark => mark.TextContent));
    }

    private static IEnumerable<string> Heads(IRenderedFragment card) => card.FindAll(".numbers thead th").Select(head => head.TextContent);

    private static IEnumerable<string> Rows(IRenderedFragment card) => card.FindAll(".numbers tbody tr").Select(row => string.Join(' ', row.Children.Select(cell => cell.TextContent)));

    private IRenderedComponent<BarGraph> Graph(Axis up, params GraphBar[] bars) => RenderComponent<BarGraph>(p => p.Add(b => b.Label, "By level").Add(b => b.BarHead, "Level").Add(b => b.YAxis, up).Add(b => b.Bars, bars));

    private IRenderedComponent<GraphCard> Card(GraphKey[] keys, Axis up, params GraphBar[] bars) => Card(false, keys, up, bars);

    private IRenderedComponent<GraphCard> Lying(GraphKey[] keys, Axis up, params GraphBar[] bars) => Card(true, keys, up, bars);

    private IRenderedComponent<GraphCard> Card(bool isLying, GraphKey[] keys, Axis up, GraphBar[] bars) => RenderComponent<GraphCard>(p => p.Add(c => c.Title, "By level").Add(c => c.Keys, keys)
        .AddChildContent<BarGraph>(g => g.Add(b => b.Label, "By level").Add(b => b.BarHead, "Level").Add(b => b.YAxis, up).Add(b => b.Bars, bars).Add(b => b.Horizontal, isLying)));
}
