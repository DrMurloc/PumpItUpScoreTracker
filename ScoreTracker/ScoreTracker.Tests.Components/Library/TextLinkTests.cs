using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TextLinkTests : ComponentTestBase
{
    [Fact]
    public void TheArrowStaysWithTheLastWord()
    {
        var link = RenderComponent<TextLink>(p => p
            .Add(l => l.Href, "/Scores").Add(l => l.Arrow, Arrow.On).AddChildContent("See all 90 scores"));

        Assert.Equal("See all 90 scores", link.Find("a").TextContent);
        Assert.Equal("scores", link.Find(".keep").TextContent);
        Assert.Single(link.FindAll(".keep > svg"));
        Assert.Null(link.Find("a").GetAttribute("data-address"));
    }

    [Fact]
    public void TheWayBackHasItsArrowInFront()
    {
        var link = RenderComponent<TextLink>(p => p
            .Add(l => l.Href, "/Rankings").Add(l => l.Arrow, Arrow.Back).AddChildContent("Rankings"));

        Assert.Equal("svg", link.Find("a").FirstElementChild!.LocalName);
        Assert.Empty(link.FindAll(".keep"));
    }

    [Fact]
    public void ANewTabSaysSoToAScreenReader()
    {
        var link = RenderComponent<TextLink>(p => p
            .Add(l => l.Href, "https://example.com").Add(l => l.NewTab, true).AddChildContent("Watch on YouTube"));

        Assert.Equal("Watch on YouTube (opens a new tab)", link.Find("a").TextContent);
        Assert.Equal(("_blank", "noopener"), (link.Find("a").GetAttribute("target"), link.Find("a").GetAttribute("rel")));
    }

    [Fact]
    public void WordsWithMarkupInThemKeepIt()
    {
        var link = RenderComponent<TextLink>(p => p
            .Add(l => l.Href, "/Odin").Add(l => l.Arrow, Arrow.On).AddChildContent("<b>Odin</b> <i>D23</i>"));

        Assert.Equal("Odin", link.Find("b").TextContent);
        Assert.Equal("Odin D23", link.Find("a").TextContent.Trim());
    }

    [Theory]
    [InlineData("https://example.com/Communities/Invite/7c1f", "https://example.com/<wbr>Communities/<wbr>Invite/<wbr>7c1f")]
    [InlineData("/Charts/odin/", "/Charts/<wbr>odin/")]
    public void WithoutWordsItPrintsItsAddressWhichBreaksAfterItsSlashes(string address, string printed)
    {
        var link = RenderComponent<TextLink>(p => p.Add(l => l.Href, address)).Find("a");

        Assert.Equal(printed, link.InnerHtml);
        Assert.NotNull(link.GetAttribute("data-address"));
    }

    [Fact]
    public void ThePageYouAreOnIsHeardToo()
    {
        var link = RenderComponent<TextLink>(p => p.Add(l => l.Href, "/Rules").Add(l => l.IsCurrent, true).AddChildContent("Rules"));

        Assert.Equal("page", link.Find("a").GetAttribute("aria-current"));
    }
}
