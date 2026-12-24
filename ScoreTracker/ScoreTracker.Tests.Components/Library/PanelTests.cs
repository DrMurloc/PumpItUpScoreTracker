using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PanelTests : ComponentTestBase
{
    [Fact]
    public void ItsHeadingHasTheNoteUnderItAndTheButtonsAtItsEnd()
    {
        var panel = RenderComponent<Panel>(p => p.Add(x => x.Title, "Peers").Add(x => x.Note, "20 players near you")
            .Add(x => x.Actions, "<button>Change</button>").AddChildContent("<p>Rows</p>"));

        Assert.Equal("Peers", panel.Find("h2.piu-h2").TextContent);
        Assert.Equal("20 players near you", panel.Find(".titles > .note").TextContent);
        Assert.Equal("Change", panel.Find(".piu-tail").TextContent);
        Assert.Equal("Rows", panel.Find(".part:not(.head)").TextContent);
        Assert.Empty(panel.FindAll(".foot"));
    }

    [Fact]
    public void AnEyebrowInPlaceOfATitleIsItsHeadingAndTheNoteStandsAtItsEnd()
    {
        var panel = RenderComponent<Panel>(p => p.Add(x => x.Eyebrow, "Altale S21").Add(x => x.Note, "Your best"));

        Assert.Equal("Altale S21", panel.Find("h2.piu-eyebrow").TextContent);
        Assert.Equal("Your best", panel.Find(".piu-tail").TextContent);
        Assert.Empty(panel.FindAll(".titles"));
    }

    [Fact]
    public void AnEyebrowBesideATitleStandsOverIt()
    {
        var panel = RenderComponent<Panel>(p => p.Add(x => x.Title, "October").Add(x => x.Eyebrow, "Weekly Charts"));

        Assert.Equal(["Weekly Charts", "October"], panel.Find(".titles").Children.Select(e => e.TextContent));
        Assert.Equal("October", panel.Find("h2").TextContent);
    }

    [Fact]
    public void ItsLevelIsForScreenReadersAndItsRowsReachTheEdges()
    {
        var panel = RenderComponent<Panel>(p => p.Add(x => x.Title, "October").Add(x => x.HeadingLevel, 3).Add(x => x.Flush, true)
            .AddChildContent("rows").Add(x => x.Foot, "See all"));

        Assert.Equal("piu-h2", panel.Find("h3").ClassName);
        Assert.NotNull(panel.Find(".part:not(.head, .foot)").GetAttribute("data-flush"));
        Assert.Equal("See all", panel.Find(".part.foot").TextContent);
    }

    [Fact]
    public void AHelpMarkAfterTheTitleIsNoPartOfItsName()
    {
        var panel = RenderComponent<Panel>(p => p.Add(x => x.Title, "Peers").Add(x => x.Help, HelpText.Peers));

        Assert.Equal("Peers", panel.Find("h2").GetAttribute("aria-label"));
        Assert.Equal("About Peers", panel.Find("h2 > .piu-help-mark").GetAttribute("aria-label"));
        Assert.Contains("at most 500 below yours", panel.Find("h2 > .piu-help").TextContent);
    }

    [Fact]
    public void WithoutAHeadingThereIsOnlyTheBody()
    {
        var panel = RenderComponent<Panel>(p => p.AddChildContent("words"));

        Assert.Equal("part", Assert.Single(panel.Find(".piu-panel").Children).ClassName);
    }
}
