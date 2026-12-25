using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PageHeadTests : ComponentTestBase
{
    [Fact]
    public void ItsNameIsThePagesOnlyHeadingAndTheRestStandsAroundIt()
    {
        var head = RenderComponent<PageHead>(p => p.Add(h => h.Title, "Charts").Add(h => h.Eyebrow, "Phoenix 2").Add(h => h.EyebrowLink, new Crumb("How it works", "/About")).Add(h => h.Note, "4,812 charts")
            .Add(h => h.Actions, "<button>Export</button>").Add(h => h.Extra, "<i>New</i>").Add(h => h.Lead, "<img>").AddChildContent("<b>bar</b>"));

        Assert.Equal("Charts", head.Find("h1.piu-h1").TextContent);
        Assert.Equal("Phoenix 2", head.Find(".crumb > p.piu-eyebrow").TextContent);
        Assert.Equal(("/About", "How it works"), (head.Find(".piu-tail > a").GetAttribute("href"), head.Find(".piu-tail").TextContent));
        Assert.Equal(["Charts", "4,812 charts", "bar", "New"], head.Find(".titles").Children.Select(e => e.TextContent));
        Assert.Equal("Export", head.Find(".in > .piu-actions").TextContent);
        Assert.NotNull(head.Find("header").GetAttribute("data-lead"));
    }

    [Fact]
    public void TheWayBackIsLinksAndLeavesThisPageOut()
    {
        var head = RenderComponent<PageHead>(p => p.Add(h => h.Title, "Members").Add(h => h.Size, Size.Small).Add(h => h.Crumbs, [new Crumb("Communities", "/Communities"), new Crumb("Bay Area Pump", "/Community")]));

        Assert.Equal("Where you are", head.Find("nav").GetAttribute("aria-label"));
        Assert.Equal([("/Communities", "Communities"), ("/Community", "Bay Area Pump")], head.FindAll("nav li > a").Select(a => (a.GetAttribute("href")!, a.TextContent)));
        Assert.Empty(head.FindAll(".piu-eyebrow"));
        Assert.Empty(RenderComponent<PageHead>(p => p.Add(h => h.Title, "Charts").Add(h => h.Crumbs, [])).FindAll(".crumb"));
    }

    [Fact]
    public void OnAPageAboutANumberTheNameGoesIntoTheSmallCapitals()
    {
        var head = RenderComponent<PageHead>(p => p.Add(h => h.Title, "PUMBILITY").Add(h => h.Eyebrow, "Phoenix 2").Add(h => h.BigNumber, "<b>17,737.55</b>"));

        Assert.Equal("Phoenix 2 · PUMBILITY", head.Find(".crumb > .piu-eyebrow").TextContent);
        Assert.Equal("PUMBILITY", Assert.Single(head.FindAll("h1")).TextContent);
        Assert.Equal("17,737.55", head.Find(".titles").TextContent.Trim());
        Assert.NotNull(head.Find("header").GetAttribute("data-number"));
    }

    [Theory]
    [Trait("Verifies", "LIB-004")]
    [InlineData(null)]
    [InlineData("")]
    public void ANameAndANoteThatAreStillComingKeepTheirPlace(string? title)
    {
        var head = RenderComponent<PageHead>(p => p.Add(h => h.Title, title).Add(h => h.Note, "").Add(h => h.Lead, "<i>A face</i>"));

        Assert.Equal(("true", "Loading"), (head.Find("h1").GetAttribute("aria-busy"), head.Find("h1").TextContent));
        Assert.Equal("true", head.Find("p.piu-lede").GetAttribute("aria-busy"));
        Assert.Equal(3, head.FindAll(".piu-skel").Count);
        Assert.Equal("piu-skel", Assert.Single(head.Find(".lead").Children).ClassName);
        Assert.Empty(RenderComponent<PageHead>(p => p.Add(h => h.Title, "Charts")).FindAll(".piu-lede"));
    }

    [Theory]
    [InlineData("Weekly Charts", null)]
    [InlineData("March of Murlocs", "some")]
    [InlineData("Tournament settings, all", "more")]
    [InlineData("The Greater Northern California Pump It Up Weekend Practice", "long")]
    [InlineData("譜面くじ引き", null)]
    [InlineData("譜面くじ引き（抽選機）", "more")]
    public void ALongNameStepsDownOnAPhoneAndLettersOfAsiaCountForMore(string title, string? length)
    {
        Assert.Equal(length, RenderComponent<PageHead>(p => p.Add(h => h.Title, title)).Find("header").GetAttribute("data-length"));
    }
}
