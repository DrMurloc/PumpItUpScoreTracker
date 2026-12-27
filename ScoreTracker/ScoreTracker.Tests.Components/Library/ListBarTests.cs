using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ListBarTests : ComponentTestBase
{
    private static readonly Choice<string>[] Orders =
    [
        new("PUMBILITY", "PUMBILITY"), new("Level", "Level") { Down = "hardest first", Up = "easiest first" }, new("Chart", "Song") { Down = "Z to A", Up = "A to Z", StartsUp = true }, new("Played", "Play order") { Up = "first to last" }
    ];

    private static readonly RenderFragment APanel = builder =>
    {
        builder.OpenComponent<FilterPanel>(0);
        builder.AddComponentParameter(1, "CountWords", "Show 16 charts");
        builder.CloseComponent();
    };

    public ListBarTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public void ItSaysHowManyThereAreHowTheyAreSortedAndEveryFilterThatIsOn()
    {
        var bar = Bar(p => p.Add(b => b.Sorts, Orders).Add(b => b.Sort, new SortBy("Level", Down: true)).Add(b => b.Filters, [new("Level") { Value = "S20 to S23" }, new("Not passed")]).AddUnmatched("aria-label", "Charts"), "1,204 charts");

        Assert.Equal(("1,204 charts", "1,204"), (bar.Find(".count").TextContent.Trim(), bar.Find(".count > b").TextContent));
        Assert.Equal("Level, hardest first", bar.Find(".order").TextContent);
        Assert.Equal(["Level: S20 to S23", "Not passed"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
        Assert.Equal(["Remove: Level: S20 to S23", "Remove: Not passed"], bar.FindAll(".piu-chip > button").Select(button => button.GetAttribute("aria-label")!));
        Assert.Equal("Charts", bar.Find(".piu-listbar").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public async Task EveryFilterThatIsOnGoesByItsOwnButtonOrAllOfThemByOne()
    {
        var on = new List<string> { "Not passed", "Remix", "Not in To Do" };
        var bar = Bar(p => p.Add(b => b.Filters, []));
        void Draw() => bar.SetParametersAndRender(p => p.Add(b => b.OnClear, () => { on.Clear(); Draw(); })
            .Add(b => b.Filters, on.Select(words => new AppliedFilter(words) { Off = Does(() => { on.Remove(words); Draw(); }) }).ToArray()));
        Draw();

        await bar.Find("[aria-label='Remove: Remix']").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Not passed", "Not in To Do"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));

        await Button(bar, "Clear all").ClickAsync(new MouseEventArgs());
        Assert.Empty(on);
        Assert.Empty(bar.FindAll(".piu-chip"));
        Assert.True(bar.Find(".on").HasAttribute("hidden"));
    }

    [Fact]
    [Trait("Verifies", "LIB-016")]
    public async Task AFilterThatThePageKeepsIsBackAsANewOne()
    {
        var saves = new TaskCompletionSource();
        var bar = Bar(p => p.Add(b => b.Filters, [new("Not passed") { Off = EventCallback.Factory.Create(this, () => saves.Task) }, new("Remix") { Off = Does(() => { }) }]));

        var press = bar.Find("[aria-label='Remove: Not passed']").ClickAsync(new MouseEventArgs());
        bar.Render();
        Assert.Equal(["Remix"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
        saves.SetResult();
        await press;
        Assert.Equal(["Not passed", "Remix"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public async Task AFilterThatIsPutBackOnWhileThePageStillCountsIsInTheBarAtOnce()
    {
        var counted = new TaskCompletionSource();
        var on = new List<string> { "Not passed", "Remix" };
        var bar = Bar(p => p.Add(b => b.Filters, []));
        void Draw() => bar.SetParametersAndRender(p => p.Add(b => b.Filters, on.Order().Select(words => new AppliedFilter(words) { Off = EventCallback.Factory.Create(this, () => { on.Remove(words); Draw(); return counted.Task; }) }).ToArray()));
        Draw();

        var press = bar.Find("[aria-label='Remove: Not passed']").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Remix"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
        on.Add("Not passed");
        Draw();
        Assert.Equal(["Not passed", "Remix"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));

        counted.SetResult();
        await press;
        Assert.Equal(["Not passed", "Remix"], bar.FindAll(".piu-chip").Select(chip => chip.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "LIB-025")]
    public void EachOrderSaysHowItRunsAndTheOneThatIsOnWhichWay()
    {
        var bar = Bar(p => p.Add(b => b.Sorts, Orders).Add(b => b.Sort, new SortBy("level", Down: false)));
        var rows = bar.FindAll("[role=menu] > button");

        Assert.Equal(["PUMBILITY: highest first", "Level: easiest first", "Song: A to Z", "Play order: first to last"], rows.Select(row => $"{row.QuerySelector(".by")!.TextContent}: {row.QuerySelector("small")!.TextContent}"));
        Assert.Equal(["false", "true", "false", "false"], rows.Select(row => row.GetAttribute("aria-checked")!));
        Assert.Equal(["down", "down", "up", "up"], rows.Select(row => row.GetAttribute("data-first")!));
        Assert.Equal("Level, easiest first", bar.Find(".order").TextContent);
        Assert.Equal((bar.Find("[role=menu]").Id, "Sort by"), (bar.Find(".order").GetAttribute("popovertarget"), bar.Find("[role=menu]").GetAttribute("aria-label")));
    }

    [Theory]
    [InlineData("Level up", "Level", false)]
    [InlineData("Chart down", "Chart", true)]
    [InlineData("Played up", "Played", false)]
    [InlineData("Gone since down", null, false)]
    public async Task ThePageHearsTheOrderAndItsDirection(string key, string? name, bool down)
    {
        var heard = new List<SortBy>();
        var bar = Bar(p => p.Add(b => b.Sorts, Orders).Add(b => b.SortChanged, sort => heard.Add(sort)));

        await bar.Find(".sorts select").ChangeAsync(new ChangeEventArgs { Value = key });

        Assert.Equal(name == null ? [] : [new SortBy(name, down)], heard);
    }

    [Fact]
    public void AnOrderThatOnlyGoesOneWayHasNoArrowAndOneTheBarDoesNotOfferIsStillSaid()
    {
        var bar = Bar(p => p.Add(b => b.Sorts, Orders).Add(b => b.Sort, new SortBy("Played", Down: true)));
        Assert.Equal(("Play order, first to last", false), (bar.Find(".order").TextContent, bar.Find(".order").HasAttribute("data-turns")));

        bar.SetParametersAndRender(p => p.Add(b => b.Sort, new SortBy("Pass difficulty", Down: true)));
        Assert.Equal("Pass difficulty", bar.Find(".order").TextContent);
        Assert.Empty(bar.FindAll("[aria-checked=true]"));
    }

    [Fact]
    [Trait("Verifies", "LIB-017")]
    public void ChoicesThatAreInTheAddressAreLinks()
    {
        var bar = Bar(p => p.Add(b => b.Sorts, Orders).Add(b => b.Sort, new SortBy("Level", Down: true)).Add(b => b.SortHref, sort => $"/Charts?Sort={sort.Name}&Dir={(sort.Down ? "desc" : "asc")}")
            .Add(b => b.Filters, [new("Not passed") { Href = "/Charts?Level=22" }]).Add(b => b.ClearHref, "/Charts").Add(b => b.ChildContent, APanel));

        Assert.Equal(["/Charts?Sort=PUMBILITY&Dir=desc", "/Charts?Sort=Level&Dir=asc", "/Charts?Sort=Chart&Dir=asc", "/Charts?Sort=Played&Dir=asc"], bar.FindAll("[role=menu] > a").Select(row => row.GetAttribute("href")!));
        Assert.Equal("/Charts?Level=22", bar.Find("a[aria-label='Remove: Not passed']").GetAttribute("href"));
        Assert.Equal(["/Charts", "/Charts"], bar.FindAll("a.piu-btn").Where(link => link.TextContent == "Clear all").Select(link => link.GetAttribute("href")!));
        Assert.Empty(bar.FindAll("select"));
    }

    [Fact]
    public void FiltersOpensThePanelAndTheWordsOfAFilterTheFieldItIsSetIn()
    {
        var bar = Bar(p => p.Add(b => b.Filters, [new("Level") { Value = "S22", Field = "level" }]).Add(b => b.ChildContent, APanel));
        var panel = bar.Find("dialog").Id;

        Assert.Equal((panel, "Filters1"), (Button(bar, "Filters1").GetAttribute("commandfor"), Button(bar, "Filters1").TextContent));
        Assert.Equal((panel, "show-modal", "level"), (bar.Find(".words > button").GetAttribute("commandfor"), bar.Find(".words > button").GetAttribute("command"), bar.Find(".words > button").GetAttribute("data-field-of")));
        Assert.Empty(bar.FindAll(".piu-listbar dialog"));

        bar.SetParametersAndRender(p => p.Add(b => b.ChildContent, (RenderFragment?)null));
        Assert.Empty(bar.FindAll("dialog, .words > button, .piu-listbar > .piu-btn"));
    }

    [Theory]
    [InlineData(Load.Ready, "84 charts", false)]
    [InlineData(Load.Refreshing, "84 charts", true)]
    [InlineData(Load.First, "", true)]
    public void WhileItCountsTheOldNumberStaysAndTheFirstTimeThereIsNone(Load load, string says, bool waits)
    {
        var bar = Bar(p => p.Add(b => b.Load, load));

        Assert.Equal((says, waits), (bar.Find(".count").TextContent.Trim(), bar.Find(".piu-listbar").GetAttribute("aria-busy") == "true"));
        Assert.Equal(waits ? 1 : 0, bar.FindAll(".count > .piu-pad").Count);
    }

    [Theory]
    [InlineData("채보 1,204개", "1,204")]
    [InlineData("No charts", "No charts")]
    [InlineData("0 of 6", "0")]
    public void TheNumberIsBoldWhereverTheLanguagePutsIt(string words, string bold)
    {
        var count = Bar(_ => { }, words).Find(".count");

        Assert.Equal((words.Replace(" ", ""), bold), (count.TextContent.Replace(" ", ""), count.QuerySelector("b")!.TextContent));
    }

    [Fact]
    public void OnAPageWithADockItsButtonsMoveThereAndComeBackWithoutIt()
    {
        RenderFragment two = builder =>
        {
            foreach (var words in new[] { "84 charts", "38 plays" })
            {
                builder.OpenComponent<ListBar>(0);
                builder.AddMultipleAttributes(1, new Dictionary<string, object> { ["CountWords"] = words, ["Sorts"] = Orders, ["ChildContent"] = APanel });
                builder.CloseComponent();
            }
        };
        var page = RenderComponent<PageFrame>(p => p.Add(f => f.ChildContent, two).Add(f => f.Foot, "<nav></nav>"));
        Assert.Empty(page.FindAll("[data-docked]"));

        page.SetParametersAndRender(p => p.Add<Dock>(f => f.Foot, d => d.Add(x => x.Main, "<button>Record a score</button>")));
        var (first, side) = (page.Find(".piu-listbar"), page.FindAll(".piu-dock .side > .piu-btn"));
        Assert.Equal(["Filters", "PUMBILITY, highest first"], side.Select(button => button.TextContent));
        Assert.Equal((first.QuerySelector(".piu-btn[commandfor]")!.GetAttribute("commandfor"), first.QuerySelector(".order")!.GetAttribute("popovertarget")), (side[0].GetAttribute("commandfor"), side[1].GetAttribute("popovertarget")));
        Assert.Equal([true, false], page.FindAll(".piu-listbar").Select(each => each.HasAttribute("data-docked")));

        page.SetParametersAndRender(p => p.Add(f => f.Foot, "<nav></nav>"));
        Assert.Empty(page.FindAll("[data-docked]"));
    }

    [Fact]
    [Trait("Verifies", "LIB-016")]
    public async Task WithAFilterThatThePageKeepsTheCountInTheDockIsBackToo()
    {
        IRenderedComponent<PageFrame>? page = null;
        page = RenderComponent<PageFrame>(p => p.Add<ListBar>(f => f.ChildContent, b => b.Add(x => x.CountWords, "84 charts").Add(x => x.ChildContent, APanel).Add(x => x.Filters, [new("Not passed") { Off = Does(() => page!.Render()) }]))
            .Add<Dock>(f => f.Foot, d => d.Add(x => x.Main, "<button>Record a score</button>")));

        await page.Find("[data-unfilter]").ClickAsync(new MouseEventArgs());

        Assert.Equal(["1", "1"], page.FindAll(".piu-btn > .piu-count").Select(count => count.TextContent));
    }

    [Fact]
    public void AListInADialogKeepsItsButtons()
    {
        RenderFragment inADialog = builder =>
        {
            builder.OpenComponent<Dialog>(0);
            builder.AddComponentParameter(1, "Title", "Saved sets");
            builder.AddComponentParameter(2, "ChildContent", (RenderFragment)(inside =>
            {
                inside.OpenComponent<ListBar>(0);
                inside.AddMultipleAttributes(1, new Dictionary<string, object> { ["CountWords"] = "3 sets", ["Sorts"] = Orders });
                inside.CloseComponent();
            }));
            builder.CloseComponent();
        };
        var page = RenderComponent<PageFrame>(p => p.Add(f => f.ChildContent, inADialog).Add<Dock>(f => f.Foot, d => d.Add(x => x.Main, "<button>Record a score</button>")));

        Assert.Empty(page.FindAll("[data-docked], .piu-dock .side"));
    }

    private IRenderedComponent<ListBar> Bar(Action<ComponentParameterCollectionBuilder<ListBar>> set, string words = "84 charts") => RenderComponent<ListBar>(p =>
    {
        p.Add(b => b.CountWords, words);
        set(p);
    });

    private EventCallback Does(Action what) => EventCallback.Factory.Create(this, what);

    private static AngleSharp.Dom.IElement Button(IRenderedFragment bar, string words) => bar.FindAll(".piu-btn").First(button => button.TextContent == words);
}
