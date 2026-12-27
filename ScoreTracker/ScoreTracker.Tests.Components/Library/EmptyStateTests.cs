using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class EmptyStateTests : ComponentTestBase
{
    public EmptyStateTests()
    {
        this.RenderStatic();
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void AListWithNothingInItSaysWhyAndOneThatDidNotLoadSaysThatAndOffersToTryAgain()
    {
        var empty = RenderComponent<EmptyState>(p => p.Add(e => e.Words, "No rivals yet").Add(e => e.Note, "Open a player and press Add as rival."));
        var failed = RenderComponent<Notice>(p => p.Add(n => n.Tone, Tone.Danger).Add(n => n.Title, "Couldn’t load the board")
            .AddChildContent("The scores are safe, only this page is missing them.").Add(n => n.Actions, "<button>Try again</button>"));

        Assert.Equal(["No rivals yet", "Open a player and press Add as rival."], empty.Find(".piu-empty").Children.Select(e => e.TextContent));
        Assert.Equal(["Couldn’t load the board", "The scores are safe, only this page is missing them.", "Try again"], failed.Find(".text").Children.Select(e => e.TextContent));
        Assert.Empty(failed.FindAll(".piu-empty"));
        Assert.Empty(empty.FindAll(".piu-notice, svg"));
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void WhatIsStillOnItsWayNeverSaysThatThereIsNothing()
    {
        var number = RenderComponent<HeroNumber>(p => p.Add(x => x.Label, "PUMBILITY").Add(x => x.Value, null).Add(x => x.Note, "Import scores to get yours").Add(x => x.Load, Load.First));
        var tiles = RenderComponent<StatTiles>(p => p.Add(x => x.Label, "Yours").Add(x => x.Items, [new StatItem("PUMBILITY", null) { Note = "Needs 50 scores" }]).Add(x => x.Load, Load.First));
        var rows = RenderComponent<StatTiles>(p => p.Add(x => x.Label, "Yours").Add(x => x.Items, Enumerable.Range(1, 5).Select(at => new StatItem($"Number {at}", null) { Note = "Needs 50 scores" }).ToArray()).Add(x => x.Load, Load.First));
        var facts = RenderComponent<FactRows>(p => p.Add(x => x.Items, [new Fact("Steps by")]).Add(x => x.Load, Load.First));

        var charts = RenderComponent<ChartList>(p => p.Add(x => x.Empty, "Unknown list").Add(x => x.Load, Load.First));
        var board = RenderComponent<Board<BoardEntry>>(p => p.Add(x => x.Rows, []).Add(x => x.Columns, []).Add(x => x.Empty, "Unknown board").Add(x => x.Load, Load.First));

        var table = RenderComponent<Table<string>>(p => p.Add(x => x.Label, "Played last").Add(x => x.Columns, [new("Started", at => at)]).Add(x => x.Empty, "Unknown table").Add(x => x.Load, Load.First));
        var graph = RenderComponent<GraphCard>(p => p.Add(x => x.Title, "PUMBILITY").Add(x => x.Load, Load.First).AddChildContent<LineGraph>(line => line.Add(x => x.Label, "PUMBILITY, by week").Add(x => x.Series, [new("PUMBILITY", [null])]).Add(x => x.XAxis, new()).Add(x => x.YAxis, new())));

        Assert.All(new IRenderedFragment[] { number, tiles, rows, facts, charts, board, table, graph }, part =>
        {
            Assert.DoesNotMatch("–|Unknown|Needs|Import", part.Markup);
            Assert.NotEmpty(part.FindAll(".piu-skel"));
            Assert.NotEmpty(part.FindAll("[aria-busy=true]"));
        });
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public async Task WithNothingLeftItNamesTheFilterThatBringsBackTheMostAndOnePressTakesItOff()
    {
        var off = new List<string>();
        AppliedFilter On(string words, string? value, int without) => new(words) { Value = value, Without = without, Off = EventCallback.Factory.Create(this, () => off.Add(words)) };
        var empty = RenderComponent<EmptyState>(p => p.Add(e => e.Words, "No charts match these filters").Add(e => e.Filters, [On("Remix", null, 3), On("Not passed", null, 12), On("Level", "S22", 0)]).Add(e => e.Actions, "<button>Clear all</button>"));

        Assert.Equal("Without “Not passed” there are 12.", empty.Find("p").TextContent);
        Assert.Equal(["Take it off", "Clear all"], empty.FindAll(".piu-actions > button").Select(button => button.TextContent));
        await empty.Find(".piu-actions > .piu-btn").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Not passed"], off);

        empty.SetParametersAndRender(p => p.Add(e => e.Filters, [On("Level", "S22", 1), On("Remix", null, 0)]));
        Assert.Equal("Without “Level: S22” there is 1.", empty.Find("p").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public void WhereNoFilterAloneIsInTheWayNoneIsNamedAndOneInTheAddressIsALink()
    {
        var empty = RenderComponent<EmptyState>(p => p.Add(e => e.Words, "No charts match these filters").Add(e => e.Filters, [new("Remix"), new("Not passed")]));
        Assert.Empty(empty.FindAll("p, .piu-actions"));

        empty.SetParametersAndRender(p => p.Add(e => e.Filters, [new("Remix") { Without = 4, Href = "/Charts?Passed=No" }]));
        Assert.Equal(("Take it off", "/Charts?Passed=No"), (empty.Find("a.piu-btn").TextContent, empty.Find("a.piu-btn").GetAttribute("href")));
    }

    [Theory]
    [InlineData(false, "b")]
    [InlineData(true, "p")]
    public void InAWidgetItIsOneMutedLine(bool small, string element)
    {
        var empty = RenderComponent<EmptyState>(p => p.Add(e => e.Words, "No session this week.").Add(e => e.Small, small).Add(e => e.Actions, "<button>Find a chart</button>")).Find(".piu-empty");

        Assert.Equal((small, element), (empty.HasAttribute("data-line"), empty.FirstElementChild!.LocalName));
        Assert.Equal("Find a chart", empty.QuerySelector(".piu-actions > button")!.TextContent);
    }
}
