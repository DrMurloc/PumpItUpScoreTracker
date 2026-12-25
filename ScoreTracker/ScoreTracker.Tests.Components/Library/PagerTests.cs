using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PagerTests : ComponentTestBase
{
    [Theory]
    [InlineData(1, "1 2 3 4 … 25")]
    [InlineData(4, "1 2 3 4 5 … 25")]
    [InlineData(5, "1 … 4 5 6 … 25")]
    [InlineData(13, "1 … 12 13 14 … 25")]
    [InlineData(25, "1 … 22 23 24 25")]
    public void ItHasTheEndsAndThePagesAroundYou(int page, string shown)
    {
        var pager = Pager(page, 1204);

        Assert.Equal(shown, string.Join(" ", pager.FindAll(".no, .gap").Select(one => one.TextContent)));
        Assert.Equal($"{page}", pager.Find("[aria-current=page]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-008")]
    public void EachPageIsALinkToItsAddress()
    {
        var pager = Pager(2, 754);

        Assert.Equal("?page=3", pager.FindAll("a.no").Single(page => page.TextContent == "3").GetAttribute("href"));
        Assert.Equal(("?page=1", "?page=3"), (pager.Find("[rel=prev]").GetAttribute("href"), pager.Find("[rel=next]").GetAttribute("href")));
        Assert.Equal("51 to 100 of 754", pager.Find(".piu-pager > .of").TextContent);
        Assert.Empty(pager.FindAll("button"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-008")]
    public void AnAddressPastTheEndShowsTheLastPageAndNothingAfterIt()
    {
        var pager = Pager(40, 754);

        Assert.Equal(("16", "751 to 754 of 754"), (pager.Find("[aria-current=page]").TextContent, pager.Find(".piu-pager > .of").TextContent));
        Assert.Equal((null, "true"), (pager.Find("[rel=next]").GetAttribute("href"), pager.Find("[rel=next]").GetAttribute("aria-disabled")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [Trait("Verifies", "GAMELIB-008")]
    public void WithOnePageThereIsNothingToTurn(int count)
    {
        Assert.Empty(Pager(1, count).Nodes);
    }

    [Fact]
    public async Task InADialogItSendsThePageInstead()
    {
        var heard = new List<int>();
        var pager = RenderComponent<Pager>(p => p.Add(x => x.Page, 1).Add(x => x.Count, 120).Add(x => x.PageChanged, EventCallback.Factory.Create<int>(this, heard.Add)));

        await pager.Find(".step:last-of-type").ClickAsync(new MouseEventArgs());
        await pager.FindAll(".no")[2].ClickAsync(new MouseEventArgs());

        Assert.Equal([2, 3], heard);
        Assert.True(pager.Find(".step").HasAttribute("disabled"));
    }

    [Fact]
    public async Task OneButtonShowsMoreSaysHowManyCameAndLeavesWithTheLast()
    {
        var page = 1;
        var pager = RenderComponent<Pager>(p => p.Add(x => x.LoadMore, true).Add(x => x.PerPage, 20).Add(x => x.Count, 47).Add(x => x.Page, page).Add(x => x.PageChanged, EventCallback.Factory.Create<int>(this, next => page = next)));
        Assert.Equal(("Show 20 more", "20 of 47", ""), (pager.Find("button").TextContent.Trim(), pager.Find(".of").TextContent, pager.Find("[role=status]").TextContent));

        await pager.Find("button").ClickAsync(new MouseEventArgs());
        pager.SetParametersAndRender(p => p.Add(x => x.Page, page));
        Assert.Equal(("Show 7 more", "20 more shown"), (pager.Find("button").TextContent.Trim(), pager.Find("[role=status]").TextContent));

        await pager.Find("button").ClickAsync(new MouseEventArgs());
        pager.SetParametersAndRender(p => p.Add(x => x.Page, page));
        Assert.Empty(pager.FindAll("button"));
        Assert.Equal(("That’s all 47", "7 more shown"), (pager.Find(".all").TextContent, pager.Find("[role=status]").TextContent));
    }

    private IRenderedComponent<Pager> Pager(int page, int count) => RenderComponent<Pager>(p => p.Add(x => x.Page, page).Add(x => x.Count, count).Add(x => x.PageHref, to => $"?page={to}"));
}
