using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SectionHeadTests : ComponentTestBase
{
    [Fact]
    public void TheCountAndTheMarkFollowTheTitleAndAreNoPartOfIt()
    {
        var head = RenderComponent<SectionHead>(p => p.Add(h => h.Title, "Your peers").Add(h => h.Count, 1204).Add(h => h.Help, HelpText.Peers).Add(h => h.Note, "You’re #11 of 94")
            .Add(h => h.Number, "2").Add(h => h.Actions, "<a>See all</a>").AddChildContent("<i>New</i>"));

        Assert.Equal("Your peers", head.Find("h2.piu-h2").TextContent);
        Assert.Equal("1,204", head.Find("h2 + .n").TextContent);
        Assert.Equal("About Your peers", head.Find(".line > .piu-help-mark").GetAttribute("aria-label"));
        Assert.Equal("New", head.Find(".line > i").TextContent);
        Assert.Equal(("You’re #11 of 94", "2", "See all"), (head.Find(".note").TextContent, head.Find(".no").TextContent, head.Find(".end").TextContent));
        Assert.NotNull(head.Find(".piu-sectionhead").GetAttribute("data-numbered"));
    }

    [Fact]
    public void ACountOfNothingIsDrawnToo()
    {
        Assert.Equal("0", RenderComponent<SectionHead>(p => p.Add(h => h.Title, "To Do").Add(h => h.Count, 0)).Find(".n").TextContent);
        Assert.Empty(RenderComponent<SectionHead>(p => p.Add(h => h.Title, "To Do")).FindAll(".n"));
    }

    [Theory]
    [InlineData(2, "h2")]
    [InlineData(3, "h3")]
    public void ItsLevelIsForScreenReaders(int level, string element)
    {
        Assert.Equal(element, RenderComponent<SectionHead>(p => p.Add(h => h.Title, "Your scores").Add(h => h.HeadingLevel, level)).Find(".piu-h2").LocalName);
    }

    [Theory]
    [InlineData("Where this score stands..", null, true)]
    [InlineData("Where this score stands", null, false)]
    [InlineData("Where this score stands", 12, true)]
    [InlineData("このスコアがピアの中", null, true)]
    [InlineData("すべて見る", null, false)]
    public void ALongTitleSaysSoSoThatItsLinkGoesUnderIt(string title, int? count, bool isLong)
    {
        Assert.Equal(isLong, RenderComponent<SectionHead>(p => p.Add(h => h.Title, title).Add(h => h.Count, count)).Find(".piu-sectionhead").HasAttribute("data-long"));
    }
}
