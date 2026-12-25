using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartListTests : ComponentTestBase
{
    private static readonly Column<ChartItem>[] Length = [new("Length", item => item.Chart.Song.Duration.ToString(@"m\:ss")) { Number = true, SortKey = item => item.Chart.Song.Duration }];

    private static readonly ChartItem Top = On("Odin D23"), Passed = On("Cycling! D20"), Unplayed = On("Big Daddy D23");

    public ChartListTests()
    {
        this.RenderStatic();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-006")]
    public void ThereAreThreeLooksAndEachDrawsEveryChart()
    {
        Assert.Equal(["Comfortable", "Compact", "Table"], Enum.GetNames<UiDensity>());
        foreach (var (look, part) in new[] { (UiDensity.Comfortable, ".piu-chart"), (UiDensity.Compact, ".piu-tile"), (UiDensity.Table, ".piu-chartrow") })
        {
            var list = List([Top, Passed, Unplayed], look);

            Assert.Equal((look.ToString().ToLowerInvariant(), 3), (list.Find(".piu-chartlist").GetAttribute("data-density"), list.FindAll(part).Count));
            Assert.Equal([Top, Passed, Unplayed], list.FindAll("[data-chart]").Select(chart => new[] { Top, Passed, Unplayed }.Single(item => $"{item.Chart.Id}" == chart.GetAttribute("data-chart"))));
        }
    }

    [Theory]
    [InlineData(UiDensity.Comfortable, ".foot > .start")]
    [InlineData(UiDensity.Compact, ".piu-value")]
    [InlineData(UiDensity.Table, ".fact > .by")]
    [Trait("Verifies", "GAMELIB-006")]
    public void TheNumberItIsSortedByShowsInAllThree(UiDensity look, string where)
    {
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed]).Add(l => l.Density, look).Add(l => l.Columns, Length).Add(l => l.Sort, new SortBy("Length", true)));

        Assert.Equal(["2:07", "2:00"], list.FindAll(where).Select(number => number.TextContent.Replace("Length", "").Trim()));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void ABorderEveryChartWouldHaveIsNotDrawnAndTheKeySaysItOnce()
    {
        var list = List([Top, On("4NT S22")], UiDensity.Comfortable);

        Assert.Empty(list.FindAll("[data-state]"));
        Assert.Equal(["All of these are in your top 50"], list.FindAll(".key li:not(.peers)").Select(line => line.TextContent));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void WhereTheyDifferEachHasItsOwnAndTheKeyNamesOnlyThose()
    {
        var list = List([Top, Passed, Unplayed], UiDensity.Compact);

        Assert.Equal(["top", "passed", null], list.FindAll(".piu-tile").Select(tile => tile.GetAttribute("data-state")));
        Assert.Equal(["In your top 50", "Passed"], list.FindAll(".key li").Select(line => line.TextContent));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void ToDoOnAChartOfAnAllTop50ListIsNewsAndIsDrawn()
    {
        var list = List([Top, On("4NT S22") with { Yours = [ChartState.ToDo, ChartState.Top50] }], UiDensity.Compact);

        Assert.Equal([null, "todo"], list.FindAll(".piu-tile").Select(tile => tile.GetAttribute("data-state")));
        Assert.Equal(["All of these are in your top 50", "To Do"], list.FindAll(".key li").Select(line => line.TextContent));
    }

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Table)]
    [Trait("Verifies", "GAMELIB-004")]
    [Trait("Verifies", "GAMELIB-009")]
    public void SomeoneElsesScoresHaveNoBordersNoMarksNoColorsAndNoKey(UiDensity look)
    {
        var list = List([Top with { ScoreOf = SamplePlayers.Twistr }, Passed with { ScoreOf = SamplePlayers.Twistr }], look);

        Assert.Empty(list.FindAll("[data-state], .piu-mark, .key, .piu-score[style], [popovertarget]"));
    }

    [Fact]
    public void AGroupWithNothingLeftIsNotDrawnAndWithoutAnyTheListSaysWhy()
    {
        var groups = new ChartGroup[] { new("Strong", [Top]) { Color = TierColor.VeryHigh, Note = "1 of 1 in your top 50" }, new("Solid", []) };
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Groups, groups).Add(l => l.Empty, "No charts match these filters"));

        Assert.Equal(["Strong"], list.FindAll(".piu-band .name:not(a)").Select(name => name.TextContent));
        list.SetParametersAndRender(p => p.Add(l => l.Groups, [groups[1]]));
        Assert.Empty(list.FindAll(".piu-band, .key"));
        Assert.Equal("No charts match these filters", list.Find(".piu-empty").TextContent.Trim());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-004")]
    [InlineData(MixEnum.Phoenix2, UiDensity.Comfortable, "Odin D23", 1)]
    [InlineData(MixEnum.Phoenix2, UiDensity.Table, "Odin D23", 1)]
    [InlineData(MixEnum.Phoenix2, UiDensity.Compact, "Odin D23", 0)]
    [InlineData(MixEnum.XX, UiDensity.Comfortable, "Odin D23", 0)]
    [InlineData(MixEnum.Phoenix2, UiDensity.Comfortable, "ERRORCODE: 0 S25", 0)]
    public void TheKeySaysWhatTheColorsMeanWhereAScoreHasOne(MixEnum mix, UiDensity look, string chart, int times)
    {
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [SampleScores.On(chart, mix)]).Add(l => l.Density, look));

        Assert.Equal(times, list.FindAll(".key .peers").Count);
    }

    [Fact]
    public async Task AHeadSendsItsOrderAndTheNextPressTurnsItRound()
    {
        var heard = new List<SortBy>();
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed]).Add(l => l.Density, UiDensity.Table).Add(l => l.Columns, Length).Add(l => l.Sort, new SortBy("PUMBILITY", true))
            .Add(l => l.SortChanged, EventCallback.Factory.Create<SortBy>(this, heard.Add)));

        await Head(list, "Length").ClickAsync(new MouseEventArgs());
        await Head(list, "PUMBILITY").ClickAsync(new MouseEventArgs());
        await Head(list, "Chart").ClickAsync(new MouseEventArgs());

        Assert.Equal([new("Length", true), new("PUMBILITY", false), new("Chart", false)], heard);
        Assert.Equal("PUMBILITY, highest first", list.Find(".heads [aria-pressed=true]").TextContent);
    }

    [Fact]
    public void AColumnThatIsNotTickedIsLeftOutUnlessTheListIsSortedByIt()
    {
        Column<ChartItem>[] columns = [Length[0], new("Artist", item => item.Chart.Song.Artist), new("BPM", _ => "170") { Number = true, SortKey = _ => 170 }];
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top]).Add(l => l.Density, UiDensity.Table).Add(l => l.Columns, columns).Add(l => l.Shown, new HashSet<string> { "Artist" }).Add(l => l.Sort, new SortBy("BPM", true)));

        Assert.Equal(["Artist", "BPM"], list.FindAll(".heads > [data-column]").Select(head => head.GetAttribute("data-column")));
        Assert.Equal(2, list.FindAll(".fact").Count - list.FindAll(".heads .fact").Count);
    }

    [Fact]
    public void AGroupThatTakesTheNextOnesPlaceDoesNotTakeOverWhatWasFolded()
    {
        ChartGroup Tier(string name, string? remembered, ChartItem item) => new(name, [item]) { RememberAs = remembered };
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Groups, [Tier("Strong", "tiers-strong", Top), Tier("Solid", "tiers-solid", Passed)]));
        var solid = list.FindComponents<TierSection>()[1].Instance;

        list.SetParametersAndRender(p => p.Add(l => l.Groups, [Tier("Solid", "tiers-solid", Passed)]));

        Assert.Equal("Solid", list.Find(".piu-band .name:not(a)").TextContent);
        Assert.Same(solid, list.FindComponent<TierSection>().Instance);
    }

    [Fact]
    public void OnAPageWithoutAConnectionALongListColorsYourScoresAndHasNoBoxesInIt()
    {
        var still = List([Top, Passed], UiDensity.Comfortable);
        this.RenderInteractive();
        var live = List([Top, Passed], UiDensity.Comfortable);

        Assert.StartsWith("--score:", still.Find(".piu-score").GetAttribute("style"));
        Assert.Empty(still.FindAll("[popover], [popovertarget]"));
        Assert.Equal(2, live.FindAll("[popovertarget]").Count);
        Assert.Empty(live.FindAll("[popover]"));
    }

    [Theory]
    [InlineData(UiDensity.Comfortable, 12)]
    [InlineData(UiDensity.Compact, 18)]
    [InlineData(UiDensity.Table, 8)]
    [Trait("Verifies", "LIB-010")]
    public void OnItsWayItShowsTheShapesOfItsLook(UiDensity look, int shapes)
    {
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Density, look).Add(l => l.Load, Load.First).Add(l => l.Empty, "No charts match these filters"));

        Assert.DoesNotContain("No charts", list.Markup);
        Assert.Equal("true", list.Find(".piu-loading").GetAttribute("aria-busy"));
        Assert.Equal(shapes, list.FindComponent<Loading>().Instance.Count);
        Assert.NotEmpty(list.FindAll(".piu-skel"));
    }

    private static AngleSharp.Dom.IElement Head(IRenderedFragment list, string words) => list.FindAll(".heads .sort").Single(head => head.TextContent.Split(',')[0] == words);

    private static ChartItem On(string chart) => SampleScores.On(chart, MixEnum.Phoenix2);

    private IRenderedComponent<ChartList> List(ChartItem[] items, UiDensity look) => RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, look).Add(l => l.Empty, "No scores yet"));
}
