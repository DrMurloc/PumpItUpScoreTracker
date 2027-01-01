using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;
using Examples = ScoreTracker.Storybook.Examples;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TableTests : ComponentTestBase
{
    private static readonly Song[] Ten =
    [
        new("Odin", 127), new("4NT", 105), new("Cleaner", null), new("8 6", 266), new("Altale", 153), new("See", 119), new("INFINITY", 119), new("Gargoyle", 378), new("Paradoxx", 157), new("Dancing", 118)
    ];

    private static readonly Column<Song> Name = new("Chart", song => song.Name) { SortKey = song => song.Name };
    private static readonly Column<Song> Length = new("Length", song => song.Seconds) { Number = true, SortKey = song => song.Seconds };

    public TableTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-023")]
    public async Task APressOnAHeadSortsASecondOneTurnsItRoundAndARowWithoutAValueStaysLastBothWays()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, Length]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs"));
        Assert.Equal(Ten.Select(song => song.Name), Names(table));

        await Head(table, "Length").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Gargoyle", "8 6", "Paradoxx", "Altale", "Odin", "See", "INFINITY", "Dancing", "4NT", "Cleaner"], Names(table));
        Assert.Equal("descending", table.Find("thead th:last-child").GetAttribute("aria-sort"));

        await Head(table, "Length").ClickAsync(new MouseEventArgs());
        Assert.Equal(["4NT", "Dancing", "See", "INFINITY", "Odin", "Altale", "Paradoxx", "8 6", "Gargoyle", "Cleaner"], Names(table));
        Assert.Equal("ascending", table.Find("thead th:last-child").GetAttribute("aria-sort"));
    }

    [Fact]
    [Trait("Verifies", "LIB-023")]
    public async Task WordsStartFromAAndANumberInThemCountsAsOne()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name]).Add(t => t.Items, [new("Player 10", null), new("player 9", null), new("Ödin", null), new("Zero", null), new("", null)]).Add(t => t.Label, "Songs"));

        await Head(table, "Chart").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Ödin", "player 9", "Player 10", "Zero", "–"], Names(table));
    }

    [Theory]
    [Trait("Verifies", "LIB-023")]
    [InlineData(typeof(Examples.Table.YourBestCharts), 4)]
    [InlineData(typeof(Examples.Table.YouAndTwistr), 4)]
    [InlineData(typeof(Examples.Table.InItalian), 4)]
    [InlineData(typeof(Examples.HelpTip.OnAColumnHead), 4)]
    public async Task EveryHeadOfItsExamplesSortsBothWays(Type example, int heads)
    {
        var table = RenderComponent<DynamicComponent>(p => p.Add(d => d.Type, example));
        Assert.Equal(heads, table.FindAll("thead .sort").Count);

        for (var head = 0; head < heads; head++)
        {
            var orders = new List<string>();
            for (var press = 0; press < 2; press++)
            {
                await table.FindAll("thead .sort")[head].ClickAsync(new MouseEventArgs());
                Assert.True(table.FindAll("thead th")[head].HasAttribute("aria-sort"));
                orders.Add(string.Join(", ", Names(table)));
            }

            Assert.NotEqual(orders[0], orders[1]);
        }
    }

    [Fact]
    public async Task APageThatHoldsTheOrderHearsEachPressAndDecides()
    {
        var heard = new List<SortBy>();
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, Length]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs").Add(t => t.Sort, new SortBy("Length", true)).Add(t => t.SortChanged, EventCallback.Factory.Create<SortBy>(this, heard.Add)));

        await Head(table, "Length").ClickAsync(new MouseEventArgs());
        await Head(table, "Chart").ClickAsync(new MouseEventArgs());

        Assert.Equal([new("Length", false), new("Chart", false)], heard);
        Assert.Equal("Gargoyle", Names(table).First());
    }

    [Fact]
    [Trait("Verifies", "LIB-017")]
    public void WithAddressesAHeadIsALinkAndTheRowsAreInOrderWithoutALiveConnection()
    {
        this.RenderStatic();
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, Length]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs").Add(t => t.Sort, new SortBy("Length", true)).Add(t => t.SortHref, sort => $"?sort={sort.Name}{(sort.Down ? "-down" : "")}"));

        Assert.Equal(["?sort=Chart", "?sort=Length"], table.FindAll("thead a").Select(head => head.GetAttribute("href")));
        Assert.Equal("Gargoyle", Names(table).First());
        Assert.Empty(table.FindAll("button"));
    }

    [Fact]
    public void OnAPlainPageAHeadNobodyListensToIsNoButton()
    {
        this.RenderStatic();
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, Length]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs"));

        Assert.Empty(table.FindAll("thead :is(button, a)"));
        Assert.Equal(["Chart", "Length"], table.FindAll("thead th").Select(head => head.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-023")]
    public void ColumnsLeaveInTheOrderTheyWereGivenAndTheFirstNeverDoes()
    {
        Column<Song> Extra(string title, int drop, bool isNumber = true) => new(title, _ => "1") { Number = isNumber, Drop = drop };
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name with { Drop = 1 }, Extra("Score", 0), Extra("PUMBILITY", 0), Extra("Length", 2), Extra("Played", 3), Extra("Artist", 1, false)]).Add(t => t.Items, Ten[..1]).Add(t => t.Label, "Songs"));
        int? Gone(int column) => int.TryParse(table.Find($"thead th:nth-child({column})").GetAttribute("data-until"), out var width) ? width : null;

        Assert.Equal([null, null, null], new[] { Gone(1), Gone(2), Gone(3) });
        Assert.True(Gone(6) > Gone(4) && Gone(4) > Gone(5));
        Assert.Equal(table.FindAll("thead th").Select(head => head.GetAttribute("data-until")), table.FindAll("tbody tr > *").Select(cell => cell.GetAttribute("data-until")));
        Assert.Equal($"{Gone(5)}", table.Find("thead th:nth-child(3)").GetAttribute("data-end"));
    }

    [Fact]
    [Trait("Verifies", "LIB-023")]
    public void AColumnOfScoresAsksForMoreRoomSoTheNextOneLeavesSooner()
    {
        Column<Song> last = new("Length", song => song.Seconds) { Number = true, Drop = 1 };
        string? LeavesAt(Column<Song> scores) => RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, scores, last]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs")).Find("thead th:last-child").GetAttribute("data-until");

        Assert.Equal(("22", "24"), (LeavesAt(new("Score", _ => 982_276) { Number = true }), LeavesAt(new("Score", _ => Score) { Number = true })));
    }

    [Theory]
    [InlineData(null, "22")]
    [InlineData("2rem", "18")]
    [InlineData("12.5rem", "30")]
    [InlineData("62rem", "78")]
    [InlineData("99rem", "84")]
    [InlineData("20%", "22")]
    [Trait("Verifies", "LIB-023")]
    public void AWidthInRemSaysHowMuchRoomAColumnAsksFor(string? width, string leavesAt)
    {
        Column<Song> last = new("Length", song => song.Seconds) { Number = true, Drop = 1 };

        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, new("Score", _ => 982_276) { Number = true, Width = width }, last]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs"));

        Assert.Equal(leavesAt, table.Find("thead th:last-child").GetAttribute("data-until"));
    }

    [Fact]
    public void ANumberStandsAtTheRightIsWrittenWithItsThousandsAndOneThatIsMissingIsADash()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, new("Plays", song => song.Seconds * 100) { Number = true, QuietWhen = song => song.Seconds < 110 }]).Add(t => t.Items, Ten[..3]).Add(t => t.Label, "Plays"));

        Assert.Equal(["12,700", "10,500", "–"], table.FindAll("tbody td").Select(cell => cell.TextContent));
        Assert.Equal(["n", "n quiet", "n"], table.FindAll("tbody td").Select(cell => cell.ClassName));
    }

    [Fact]
    public void ARowSaysWhoseItIsAndItsFirstCellIsTheLinkTheWholeRowPresses()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name, Length]).Add(t => t.Items, Ten[..4]).Add(t => t.Label, "Songs").Add(t => t.RowHref, song => $"/{song.Name}")
            .Add(t => t.RowMark, song => song.Name switch { "Odin" => RowMark.You, "4NT" => RowMark.Picked, "Cleaner" => RowMark.Off, _ => RowMark.None }));

        Assert.Equal(["you", "picked", "off", null], table.FindAll("tbody tr").Select(row => row.GetAttribute("data-mark")));
        Assert.Equal(["/Odin", "/4NT", "/Cleaner", "/8 6"], table.FindAll("tbody tr[data-href] > th[scope=row] > a").Select(link => link.GetAttribute("href")));
        Assert.Equal("4NT, picked", table.Find("tbody tr:nth-child(2) > th").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-004")]
    [Trait("Verifies", "LIB-010")]
    public void OnItsWayItShowsItsHeadsAndGreyRowsAndNeverSaysThatThereIsNothing()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name with { Width = "60%" }, Length]).Add(t => t.Label, "Songs").Add(t => t.Load, Load.First).Add(t => t.Empty, "No songs yet."));

        Assert.Equal(("Chart Length", 8, "true"), (string.Join(' ', table.FindAll("thead th").Select(head => head.TextContent)), table.FindAll("tbody tr[aria-hidden]").Count, table.Find(".piu-tablebox").GetAttribute("aria-busy")));
        Assert.DoesNotContain("No songs", table.Markup);
        Assert.StartsWith("width:100%;max-width:7rem", table.Find("tbody th > .piu-skel").GetAttribute("style"));

        table.SetParametersAndRender(p => p.Add(t => t.Items, Ten[..3]));
        Assert.Equal(3, table.FindAll("tbody tr[aria-hidden]").Count);

        table.SetParametersAndRender(p => p.Add(t => t.Load, Load.Refreshing));
        Assert.Equal(("Odin", "true"), (Names(table).First(), table.Find(".piu-tablebox").GetAttribute("aria-busy")));

        table.SetParametersAndRender(p => p.Add(t => t.Load, Load.Ready).Add(t => t.Items, []));
        Assert.Equal(("No songs yet.", "2"), (table.Find("tbody td").TextContent, table.Find("tbody td").GetAttribute("colspan")));
    }

    [Fact]
    public void ATableOfWorthHasSevenStepsOfColorColumnsOfOneWidthAndTheNumberBehindTheRoundedOne()
    {
        Column<int> Grade(string name, double times) => new(name, level => Math.Round(level * times)) { Number = true, Step = level => level - 20, Exact = level => level * times };
        var table = RenderComponent<Table<int>>(p => p.Add(t => t.Columns, [new("Level", level => level), Grade("SSS+", 1.25), Grade("SSS", 1.1)]).Add(t => t.Items, [30, 23]).Add(t => t.Label, "Worth").Add(t => t.FindsEqual, "the closest one"));

        Assert.Equal(("", "--cols:2"), (table.Find("table").GetAttribute("data-worth"), table.Find("table").GetAttribute("style")));
        Assert.Equal([("6", "37.5"), ("6", "33"), ("3", "28.75"), ("3", "25.3")], table.FindAll("tbody td").Select(cell => (cell.GetAttribute("data-tint"), cell.GetAttribute("data-v"))));
        Assert.Equal(["0", "-1", "-1", "-1"], table.FindAll("tbody td > button").Select(number => number.GetAttribute("tabindex")));
        Assert.Equal(("status", "the closest one"), (table.Find(".equal").GetAttribute("role"), table.Find(".equal").GetAttribute("data-words")));
    }

    [Fact]
    public void WhereNobodySaysTheExactNumberItIsReadOffTheCellInTheReadersOwnWriting()
    {
        var (was, french) = (CultureInfo.CurrentCulture, CultureInfo.GetCultureInfo("fr-FR"));
        CultureInfo.CurrentCulture = french;
        try
        {
            var table = RenderComponent<Table<int>>(p => p.Add(t => t.Columns, [new("Level", level => level), new("Worth", _ => 1367.5.ToString("N2", french)) { Step = _ => 1 }]).Add(t => t.Items, [23]).Add(t => t.Label, "Worth").Add(t => t.FindsEqual, "the closest one"));

            Assert.Equal("1367.5", table.Find("tbody td").GetAttribute("data-v"));
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
    }

    [Fact]
    public void AHeadCanBeAPictureCarryItsColorAndExplainItself()
    {
        var table = RenderComponent<Table<Song>>(p => p.Add(t => t.Columns, [Name with { Head = builder => builder.AddMarkupContent(0, "<img alt='SSS+'>") }, Length with { SortKey = null, Key = "judg-great", Help = "How long it is." }]).Add(t => t.Items, Ten).Add(t => t.Label, "Songs"));

        Assert.Equal(("Chart", "true"), (table.Find("thead .sort > .piu-hide").TextContent, table.Find("thead .sort > :has(img)").GetAttribute("aria-hidden")));
        Assert.Equal(("--key:var(--judg-great)", "About Length"), (table.Find("thead .key").GetAttribute("style"), table.Find("thead .piu-info").GetAttribute("aria-label")));
    }

    [Fact]
    public async Task TheSameRowTwiceIsTwoRowsAndEachKeepsItsPlaceInThePage()
    {
        var table = RenderComponent<Table<int>>(p => p.Add(t => t.Columns, [new("Notes", notes => notes) { Number = true, SortKey = notes => notes }]).Add(t => t.Items, [500, 1000, 500]).Add(t => t.Label, "Notes"));

        await Head(table, "Notes").ClickAsync(new MouseEventArgs());

        Assert.Equal(["1,000", "500", "500"], table.FindAll("tbody th").Select(name => name.TextContent));
    }

    private static readonly RenderFragment Score = builder =>
    {
        builder.OpenComponent<Score>(0);
        builder.AddComponentParameter(1, nameof(ScoreTracker.Components.Score.Value), SampleScores.Of("Odin D23").Entry);
        builder.AddComponentParameter(2, nameof(ScoreTracker.Components.Score.Mix), MixEnum.Phoenix2);
        builder.CloseComponent();
    };

    private static IEnumerable<string> Names(IRenderedFragment table) => table.FindAll("tbody tr > th").Select(name => name.TextContent);

    private static AngleSharp.Dom.IElement Head(IRenderedFragment table, string words) => table.FindAll("thead .sort").Single(head => head.TextContent == words);

    private sealed record Song(string Name, int? Seconds);
}
