using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DialogTests : ComponentTestBase
{
    private readonly List<bool> _heard = [];

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public void AButtonFindsItByItsIdAndItIsNamedAfterItsTitle()
    {
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Id, "filters").Add(d => d.Title, "Filters").Add(d => d.Eyebrow, "Charts")
            .Add(d => d.Lead, "<i>D23</i>").Add(d => d.End, "<button>Next</button>").AddChildContent("<p>28 charts</p>").Add(d => d.Foot, "<button>Show</button>"));
        var box = dialog.Find("dialog.piu-dialog");

        Assert.Equal("filters", box.Id);
        Assert.Equal("Filters", dialog.Find($"#{box.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal(["i", "div", "button", "button"], dialog.Find(".head").Children.Select(e => e.LocalName));
        Assert.Equal(["Charts", "Filters"], dialog.Find(".titles").Children.Select(e => e.TextContent));
        Assert.Equal(("28 charts", "Show"), (dialog.Find(".body").TextContent, dialog.Find(".foot").TextContent));
        Assert.False(box.HasAttribute("open"));
    }

    [Fact]
    public void WithSomethingBesideItHasTwoColumnsOnceItHasLoaded()
    {
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Title, "Odin").Add(d => d.Load, Load.First).AddChildContent("<p>The video</p>").Add(d => d.Beside, "<p>The board</p>"));

        Assert.Equal(("two", 0), (dialog.Find("dialog").GetAttribute("data-width"), dialog.FindAll(".column").Count));

        dialog.SetParametersAndRender(p => p.Add(d => d.Load, Load.Ready));

        Assert.Equal(["The video", "The board"], dialog.FindAll(".body > .column").Select(column => column.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public void WithAHeadingOfItsOwnItIsStillNamedAfterItsTitle()
    {
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Title, "1950").Add(d => d.Eyebrow, "Phoenix 2").Add(d => d.Heading, "<h2 tabindex=\"-1\"><a href=\"/Chart\">1950 ›</a></h2>"));

        Assert.Equal(("1950", null), (dialog.Find("dialog").GetAttribute("aria-label"), dialog.Find("dialog").GetAttribute("aria-labelledby")));
        Assert.Equal("1950 ›", dialog.Find(".titles").TextContent);
        Assert.Equal("/Chart", dialog.Find(".titles > h2 > a").GetAttribute("href"));
    }

    [Fact]
    public void WithoutAnIdItHasOneOfItsOwnAndItsXClosesIt()
    {
        var two = RenderComponent<Actions>(p => p.AddChildContent<Dialog>(d => d.Add(x => x.Title, "One")).AddChildContent<Dialog>(d => d.Add(x => x.Title, "Two")));

        Assert.Equal(2, two.FindAll("dialog").Select(d => d.Id).Distinct().Count());
        Assert.All(two.FindAll("dialog"), d => Assert.Equal((d.Id, "close", "Close"),
            (d.QuerySelector(".head > button")!.GetAttribute("commandfor"), d.QuerySelector(".head > button")!.GetAttribute("command"), d.QuerySelector(".head > button")!.GetAttribute("aria-label"))));
    }

    [Theory]
    [InlineData(Size.Small, false, "small", null)]
    [InlineData(Size.Medium, false, null, null)]
    [InlineData(Size.Large, false, "large", null)]
    [InlineData(Size.Medium, true, null, "right")]
    public void ItIsAsWideAsItIsToldAndStandsAtTheSide(Size size, bool atSide, string? width, string? side)
    {
        var box = RenderComponent<Dialog>(p => p.Add(d => d.Size, size).Add(d => d.AtSide, atSide)).Find("dialog");

        Assert.Equal((width, side), (box.GetAttribute("data-width"), box.GetAttribute("data-side")));
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(CloseRule.Freely, null, false, false)]
    [InlineData(CloseRule.AskFirst, null, true, false)]
    [InlineData(CloseRule.OnlyByButton, "none", false, true)]
    public void HowItMayBeLeftIsInThePage(CloseRule closes, string? closedBy, bool asks, bool only)
    {
        var box = RenderComponent<Dialog>(p => p.Add(d => d.Closes, closes)).Find("dialog");

        Assert.Equal((closedBy, asks, only), (box.GetAttribute("closedby"), box.HasAttribute("data-asks-first"), box.HasAttribute("data-only")));
        Assert.Equal(asks ? 1 : 0, box.QuerySelectorAll(".foot > .ask").Length);
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData("Discard this comment?", "Discard this comment?")]
    [InlineData(null, "Leave without saving?")]
    public void ItsQuestionStandsInItsFootWithTheSameTwoAnswers(string? asked, string question)
    {
        var ask = RenderComponent<Dialog>(p => p.Add(d => d.Closes, CloseRule.AskFirst).Add(d => d.Ask, asked).Add(d => d.Foot, "<button>Send</button>")).Find(".foot > .ask");

        Assert.Equal(question, ask.QuerySelector($"#{ask.GetAttribute("aria-labelledby")}")!.TextContent);
        Assert.Equal(["Keep editing", "Discard"], ask.QuerySelectorAll("button").Select(b => b.TextContent));
        Assert.Equal("button", ask.PreviousElementSibling!.LocalName);
    }

    [Theory]
    [Trait("Verifies", "LIB-004")]
    [InlineData(false, ".piu-stack > .piu-stack", 2)]
    [InlineData(true, ".piu-board > .row", 5)]
    public void WhileItLoadsItsBodyIsGreyAndItsTitleAndTheWayOutAreThere(bool flush, string shape, int count)
    {
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Title, "Odin").Add(d => d.Load, Load.First).Add(d => d.Flush, flush).AddChildContent("<p>Rows</p>"));

        Assert.Equal(count, dialog.FindAll($".body .shapes {shape}").Count);
        Assert.Empty(dialog.FindAll(".body p"));
        Assert.Equal("Odin", dialog.Find("h2").TextContent);
        Assert.Single(dialog.FindAll("[command=close]"));

        dialog.SetParametersAndRender(p => p.Add(d => d.Load, Load.Ready));
        Assert.Equal("Rows", dialog.Find(".body").TextContent);
    }

    [Fact]
    public async Task ItsArrowIsThereOnceSomethingHearsIt()
    {
        var pressed = 0;
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Title, "Achluoias"));
        Assert.Empty(dialog.FindAll("[data-back]"));

        dialog.SetParametersAndRender(p => p.Add(d => d.OnBack, () => pressed++));
        await dialog.Find(".head > [data-back]:first-child").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, pressed);
    }

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public async Task ThePageHearsThatItOpenedAndClosedAndAsksTheBrowserForNothing()
    {
        var dialog = Bound();

        await SayAsync(dialog, true);
        await SayAsync(dialog, true);
        await SayAsync(dialog, false);

        Assert.Equal([true, false], _heard);
        Assert.Null(dialog.Find("dialog").GetAttribute("data-wish"));
    }

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public async Task APageThatIsDrawnAgainLeavesADialogTheBrowserOpenedAlone()
    {
        var dialog = RenderComponent<Dialog>(p => p.Add(d => d.Title, "Words"));
        await SayAsync(dialog, true);

        for (var i = 0; i < 3; i++) dialog.SetParametersAndRender(p => p.Add(d => d.Title, $"Words {i}"));

        Assert.Null(dialog.Find("dialog").GetAttribute("data-wish"));
        Assert.False(dialog.Find("dialog").HasAttribute("open"));
    }

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public async Task ThePageOpensItFromCodeAsOftenAsItLikes()
    {
        var dialog = Bound();

        Assert.Equal("open 1", Wish(dialog, true));
        await SayAsync(dialog, true);
        Assert.Equal("open 1", Wish(dialog, true));
        await SayAsync(dialog, false);
        Assert.Equal("open 1", Wish(dialog, false));
        Assert.Equal("open 2", Wish(dialog, true));
        await SayAsync(dialog, true);
        Assert.Equal("close 3", Wish(dialog, false));
        await SayAsync(dialog, false);
        Assert.Equal([false], _heard);
    }

    [Fact]
    public void OneThatIsOpenFromTheStartSaysSoInTheFirstResponse()
    {
        Assert.Equal("open 1", RenderComponent<Dialog>(p => p.Add(d => d.Open, true)).Find("dialog").GetAttribute("data-wish"));
    }

    private IRenderedComponent<Dialog> Bound() => RenderComponent<Dialog>(p => p.Add(d => d.Title, "Loaded").Add(d => d.OpenChanged, _heard.Add));

    private static string? Wish(IRenderedComponent<Dialog> dialog, bool open)
    {
        dialog.SetParametersAndRender(p => p.Add(d => d.Open, open));
        return dialog.Find("dialog").GetAttribute("data-wish");
    }

    private static Task SayAsync(IRenderedFragment dialog, bool open)
    {
        var box = dialog.Find("dialog");
        return box.TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = box.Id!, Open = open });
    }
}
