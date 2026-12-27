using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BarGraphTests : ComponentTestBase
{
    private static readonly Axis Charts = new() { Name = "Charts" };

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
        var card = Card([new(Mark.Bar, "Singles"), new(Mark.Split, "Doubles")], Charts, new GraphBar("21") { Name = "Level 21", Parts = [new(17, "chart-singles"), new(4, "chart-doubles")] }, new GraphBar("22") { Name = "Level 22", Parts = [new(8, "chart-singles")] });

        Assert.Equal([("2", true, "flex-grow:4;--c:var(--chart-doubles)"), ("1", false, "flex-grow:17;--c:var(--chart-singles)")], card.FindAll(".col:first-child i > i").Select(part => (part.GetAttribute("data-s"), part.HasAttribute("data-split"), part.GetAttribute("style"))));
        Assert.Equal(["Level", "Singles", "Doubles", "All"], Heads(card));
        Assert.Equal(["Level 21 17 4 21", "Level 22 8 0 8"], Rows(card));
        Assert.Equal([("bar", "--c:var(--chart-singles)"), ("split", "--c:var(--chart-doubles)")], card.FindAll(".keys .mark").Select(mark => (mark.GetAttribute("data-look"), mark.GetAttribute("style"))));
        Assert.Equal("Level 22, Singles 8, Doubles 0", card.Find("[role=slider]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    public void WhereEveryBarIsAsHighTheTableDoesNotSaySoOnEveryRow()
    {
        var card = Card([new(Mark.Bar, "970,000"), new(Mark.Bar, "Under 970,000")], new Axis(0, 100) { Marks = [0, 50, 100] }, Of(40, 60), Of(30, 70), Of(20, 80));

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
        var card = Lying([new(Mark.Bar, "Behind"), new(Mark.Bar, "Ahead")], Charts, new GraphBar("Runs") { Parts = [new(-3, "graph-quiet"), new(12, "mix-primary")] }, new GraphBar("Drills") { Parts = [new(-6, "graph-quiet")] });

        Assert.Equal(["Level", "Behind", "Ahead"], Heads(card));
        Assert.Equal(["Runs 3 12", "Drills 6 0"], Rows(card));
        Assert.Equal(["--l:16.667%;--r:66.667%", "--l:33.333%;--r:0%;--c:var(--mix-primary)"], card.FindAll(".row:has(.name):nth-child(2) .fill").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(["3", "12", "6", "0"], card.FindAll(".track > .v").Select(amount => amount.TextContent));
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
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "By level").Add(c => c.Keys, [new(Mark.Bar, "Singles"), new(Mark.Split, "Doubles")]).AddChildContent<BarGraph>(g => g.Add(b => b.Label, "By level").Add(b => b.BarHead, "Level").Add(b => b.YAxis, Charts)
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
