using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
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

    [Theory]
    [InlineData(UiDensity.Comfortable, ".foot > .start")]
    [InlineData(UiDensity.Compact, ".piu-value")]
    [InlineData(UiDensity.Table, ".fact > .by")]
    [Trait("Verifies", "GAMELIB-006")]
    public void SortedByAColumnThatHoldsAPartItIsThePartThatShows(UiDensity look, string where)
    {
        Column<ChartItem>[] columns = [new("Pass difficulty", Hardness) { SortKey = item => (int?)item.Chart.Level }];
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed, Unplayed]).Add(l => l.Density, look).Add(l => l.Columns, columns).Add(l => l.Sort, new SortBy("Pass difficulty", true)));

        Assert.Equal(["Hard", "Easy", "Hard"], list.FindAll($"{where} .piu-tag").Select(tag => tag.TextContent));
        if (look == UiDensity.Compact) Assert.Equal("Odin, Double 23, 982,276, In your top 50, Hard", string.Concat(list.Find(".piu-tile").Children.Where(part => part.ClassName is "piu-hide" or "piu-value").Select(part => part.TextContent)));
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
    public void OnOnePageOfALongerListTheBordersAreDrawnEvenWhereAllOfThePageHasOne()
    {
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, On("4NT S22")]).Add(l => l.IsAPage, true));

        Assert.Equal(["top", "top"], list.FindAll(".piu-chart").Select(card => card.GetAttribute("data-state")));
        Assert.Equal(["In your top 50"], list.FindAll(".key li:not(.peers)").Select(line => line.TextContent));
    }

    [Fact]
    public void ATableForAWidePageStandsBesideItsRowsInTheTableLookAlone()
    {
        IRenderedComponent<ChartList> In(UiDensity look, params ChartItem[] items) => RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, look).Add(l => l.WideTable, "<table></table>"));

        var table = In(UiDensity.Table, Top, Passed);
        Assert.Equal((true, 1, 2), (table.Find(".piu-chartlist").HasAttribute("data-wide"), table.FindAll(".wide > table").Count, table.FindAll(".piu-chartrow").Count));
        Assert.Empty(In(UiDensity.Comfortable, Top).FindAll(".wide, .piu-chartlist[data-wide]"));
        Assert.Empty(In(UiDensity.Table).FindAll(".wide"));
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
    [InlineData("All of these are in your top 50 of their type", ChartState.Top50OfItsType, ChartState.Passed)]
    [InlineData("All of these are in your top 50", ChartState.Top50, ChartState.Passed, ChartState.PassedElsewhere)]
    [InlineData("You’ve passed all of these", ChartState.Passed, ChartState.PassedElsewhere)]
    [InlineData("You’ve passed all of these on another mix", ChartState.PassedElsewhere, ChartState.Played)]
    [Trait("Verifies", "GAMELIB-004")]
    public void WhatIsTrueOfAllOfThemLeavesNoWeakerBorderOnEachOfThem(string says, params ChartState[] yours)
    {
        foreach (var look in Enum.GetValues<UiDensity>())
        {
            var list = List([Top with { Yours = yours }, Passed with { Yours = yours }], look);

            Assert.Empty(list.FindAll("[data-state], .mine > .piu-mark"));
            Assert.Equal([says], list.FindAll(".key li:not(.peers)").Select(line => line.TextContent));
        }
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void WhereAPressPicksAToDoHasItsMarkBecauseThereIsNoBookmark()
    {
        ChartItem[] items = [Top with { Yours = [ChartState.ToDo] }, Unplayed];
        var picks = RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, UiDensity.Table).Add(l => l.OnToDo, _ => { }).Add(l => l.OnOpen, _ => { }));
        var bookmarks = RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, UiDensity.Table).Add(l => l.OnToDo, _ => { }));

        var picked = RenderComponent<ChartList>(p => p.Add(l => l.Items, [items[0] with { Picked = true }, Unplayed]).Add(l => l.Density, UiDensity.Table).Add(l => l.OnToDo, _ => { }));

        foreach (var list in new[] { picks, picked }) Assert.Equal(["todo"], list.FindAll(".mine > .piu-mark").Select(mark => mark.GetAttribute("data-is")));
        Assert.Equal((0, "true"), (bookmarks.FindAll(".mine").Count, bookmarks.Find(".piu-todo").GetAttribute("aria-pressed")));
        foreach (var list in new[] { picks, bookmarks }) Assert.Equal(["To Do"], list.FindAll(".key li:not(.peers)").Select(line => line.TextContent));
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

    [Theory]
    [Trait("Verifies", "GAMELIB-009")]
    [InlineData(ScoreColorSystem.JudgementSpectrum, 6)]
    [InlineData(ScoreColorSystem.Classic, 7)]
    [InlineData(ScoreColorSystem.Podium, 3)]
    [InlineData(ScoreColorSystem.ActualGrade, 0)]
    [InlineData(ScoreColorSystem.None, 0)]
    public void TheKeyExplainsTheColorsTheReaderPickedAndNoneWhereTheyArentAboutPeers(ScoreColorSystem set, int steps)
    {
        var list = RenderComponent<CascadingValue<ScoreColors>>(p => p.Add(v => v.Value, ScoreColors.Usual with { Set = set }).AddChildContent<ChartList>(l => l.Add(x => x.Items, [Unplayed with { Score = Top.Score, Standing = Top.Standing }])));

        Assert.Equal(steps, list.FindAll(".key .ramp > i").Count);
        Assert.Equal(steps == 0 ? 0 : 1, list.FindAll(".key").Count);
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
    [Trait("Verifies", "LIB-017")]
    public void WithAddressesAHeadIsALinkToItsOrderAndTheOneItIsSortedByLeadsToTheOtherWayRound()
    {
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed]).Add(l => l.Density, UiDensity.Table).Add(l => l.Columns, Length).Add(l => l.Sort, new SortBy("Length", true))
            .Add(l => l.SortHref, sort => $"?sort={sort.Name}{(sort.Down ? "-down" : "")}"));

        Assert.Equal(["?sort=Chart", "?sort=Length", "?sort=Score-down", "?sort=PUMBILITY-down"], list.FindAll(".heads a").Select(head => head.GetAttribute("href")));
        Assert.Equal("Length, highest first", list.Find(".heads a[aria-current=true]").TextContent);
        Assert.Empty(list.FindAll(".heads button"));
    }

    [Fact]
    public void AColumnThatIsNotTickedIsLeftOutUnlessTheListIsSortedByIt()
    {
        Column<ChartItem>[] columns = [Length[0], new("Artist", item => item.Chart.Song.Artist), new("BPM", _ => "170") { Number = true, SortKey = _ => 170 }];
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top]).Add(l => l.Density, UiDensity.Table).Add(l => l.Columns, columns).Add(l => l.Shown, new HashSet<string> { "Artist" }).Add(l => l.Sort, new SortBy("BPM", true)));

        Assert.Equal(["Artist", "BPM"], list.FindAll(".heads > [data-column]").Select(head => head.GetAttribute("data-column")));
        Assert.Equal(2, list.FindAll(".fact").Count - list.FindAll(".heads .fact").Count);
    }

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Table)]
    public void AChartThatIsInItTwiceSaysWhichOneItIs(UiDensity look)
    {
        var groups = new ChartGroup[] { new("Week of 19 Oct", [Top, Passed]), new("Week of 12 Oct", [Unplayed, Top with { Mix = MixEnum.Phoenix }]), new("Week of 5 Oct", [Top]) };
        var list = RenderComponent<ChartList>(p => p.Add(l => l.Groups, groups).Add(l => l.Density, look));

        Assert.Equal([null, null, null, "1", "2"], list.FindAll("[data-chart]").Select(chart => chart.GetAttribute("data-twin")));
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

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Table)]
    [Trait("Verifies", "GAMELIB-009")]
    public void OnAPlainPageTheBoxesComeWithTheListAndOnALiveOneWithThePress(UiDensity look)
    {
        var plain = List([Top, Passed], look);
        var firstDrawing = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed]).Add(l => l.Density, look).SetAssignedRenderMode(RenderMode.InteractiveServer));
        this.RenderInteractive();
        var live = RenderComponent<ChartList>(p => p.Add(l => l.Items, [Top, Passed]).Add(l => l.Density, look).SetAssignedRenderMode(RenderMode.InteractiveServer));

        Assert.Equal(plain.FindAll("[popovertarget]").Select(score => score.GetAttribute("popovertarget")), plain.FindAll("[popover]").Select(box => box.Id));
        Assert.Equal("#11 of 94 peers", plain.Find("[popover] .where").TextContent);
        Assert.StartsWith("--score:", firstDrawing.Find(".piu-score").GetAttribute("style"));
        Assert.Empty(firstDrawing.FindAll("[popover], [popovertarget]"));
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

    private static RenderFragment Hardness(ChartItem item) => builder =>
    {
        builder.OpenComponent<Tag>(0);
        builder.AddComponentParameter(1, nameof(Tag.Words), item.Chart.Level > 22 ? "Hard" : "Easy");
        builder.CloseComponent();
    };

    private IRenderedComponent<ChartList> List(ChartItem[] items, UiDensity look) => RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, look).Add(l => l.Empty, "No scores yet"));
}
