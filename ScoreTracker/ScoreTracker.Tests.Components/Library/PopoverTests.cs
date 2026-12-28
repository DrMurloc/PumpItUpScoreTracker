using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PopoverTests : ComponentTestBase
{
    [Fact]
    public void WhatOpensItLeadsToItsBoxAndAButtonGetsItsArrow()
    {
        var popover = RenderComponent<Popover>(p => p.Add(x => x.Label, "Rest between charts").Add<Button>(x => x.Opener, b => b.Add(x => x.Icon, IconName.Timer).AddChildContent("35 s"))
            .AddChildContent("<p>10 to 180 s</p>"));
        var (button, box) = (popover.Find("button.piu-btn"), popover.Find(".piu-pop[popover]"));

        Assert.Equal((box.Id, "false", null), (button.GetAttribute("popovertarget"), button.GetAttribute("aria-expanded"), button.GetAttribute("aria-haspopup")));
        Assert.Equal(["svg", "span", "svg"], button.Children.Select(e => e.LocalName));
        Assert.True(button.LastElementChild!.HasAttribute("data-end"));
        Assert.Equal(("group", "Rest between charts", "10 to 180 s"), (box.GetAttribute("role"), box.GetAttribute("aria-label"), box.QuerySelector(".in")!.TextContent));
    }

    [Fact]
    public void AButtonInTheBoxOpensNothing()
    {
        var popover = RenderComponent<Popover>(p => p.Add(x => x.Label, "Rest").Add<Button>(x => x.Opener).AddChildContent<Button>());

        Assert.False(popover.Find(".in > button").HasAttribute("popovertarget"));
        Assert.Empty(popover.FindAll(".in svg"));
    }

    [Theory]
    [InlineData(null, "Your peers", true)]
    [InlineData("Odin D23", "Odin D23", false)]
    public void ItsNameIsOnTopOnlyWhereTheOpenerIsOutOfSight(string? title, string shown, bool quiet)
    {
        var head = RenderComponent<Popover>(p => p.Add(x => x.Label, "Your peers").Add(x => x.Title, title).Add(x => x.Note, "94 of them")).Find(".head");

        Assert.Equal((shown, "94 of them", quiet), (head.QuerySelector("b")!.TextContent, head.QuerySelector("small")!.TextContent, head.HasAttribute("data-quiet")));
        Assert.Equal("Close", head.QuerySelector("button[data-shut]")!.GetAttribute("aria-label"));
    }

    [Fact]
    public void ABubbleStandsBeforeItsTitle()
    {
        var head = RenderComponent<Popover>(p => p.Add(x => x.Label, "Change Odin").Add(x => x.Lead, "<i>D23</i>").Add(x => x.Title, "Odin")).Find(".head");

        Assert.Equal(["I", "DIV", "BUTTON"], head.Children.Select(e => e.TagName));
    }

    [Fact]
    [Trait("Verifies", "LIB-004")]
    public void WhileItWaitsItHasThreeGreyLinesAndNoFoot()
    {
        var popover = RenderComponent<Popover>(p => p.Add(x => x.Label, "Your peers").Add(x => x.Wide, true).Add(x => x.Flush, true).Add(x => x.Load, Load.First).AddChildContent("<p>Rows</p>").Add(x => x.Foot, "As of 18 Oct"));
        var box = popover.Find(".piu-pop");

        Assert.Equal((true, "true", 3), (box.HasAttribute("data-wide"), box.GetAttribute("aria-busy"), box.QuerySelectorAll(".in .lines > .piu-skel").Length));
        Assert.False(box.QuerySelector(".in")!.HasAttribute("data-flush"));
        Assert.Empty(popover.FindAll("p, .foot"));

        popover.SetParametersAndRender(p => p.Add(x => x.Load, Load.Ready));
        Assert.Equal(("Rows", "As of 18 Oct"), (box.QuerySelector(".in[data-flush]")!.TextContent, popover.Find(".foot").TextContent));
        Assert.False(popover.Find(".piu-pop").HasAttribute("aria-busy"));
    }

    [Fact]
    public async Task ThePageFetchesWhenItOpensAndOnceEachTime()
    {
        var opened = 0;
        var popover = RenderComponent<Popover>(p => p.Add(x => x.Label, "Your peers").Add(x => x.OnOpened, () => opened++));

        foreach (var open in new[] { true, true, false, true })
            await popover.Find(".piu-pop").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = open });

        Assert.Equal(2, opened);
    }
}
