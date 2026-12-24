using Bunit;
using ScoreTracker.Recaps.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapGrudgeTests : RecapTestBase
{
    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawGrudge(Guid chart, params bool[] passes)
    {
        return Draw(Seen(DeckOf() with { Grudge = new GrudgeSlide(chart, passes) }, true));
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    public void TheChartStandsWithItsFailsAndThePasses()
    {
        var slide = DrawGrudge(LogIn.Id, false, false, false, true, false, false, false, true).Find(".grudge");

        Assert.Equal("The chart that would not die", Words(slide.QuerySelector("h2")!));
        Assert.Equal("Log In S20", Words(slide.QuerySelector(".nm")!));
        Assert.Equal("Log In S20: 6. You: 2.", Words(slide.QuerySelector("h2 + .vh")!));
        Assert.Equal(new[] { "6", "2" }, LabelsIn(slide));
        Assert.Null(slide.QuerySelector(".yet"));
        Assert.Null(slide.QuerySelector(".runs .o"));
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    public void OneThatWasNeverPassedIsStillWaiting()
    {
        var slide = DrawGrudge(LogIn.Id, false, false, false, false, false).Find(".grudge");

        Assert.Equal("It’s still waiting.", Words(slide.QuerySelector(".yet")!));
        Assert.NotNull(slide.QuerySelector(".runs .o"));
        Assert.Equal(new[] { "5", "0" }, LabelsIn(slide));
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    public void AChartThatIsGoneLeavesTheNumbersForAScreenReaderToo()
    {
        var slide = DrawGrudge(Guid.NewGuid(), false, false, false, false, false, true).Find(".grudge");

        Assert.Null(slide.QuerySelector(".pic, .nm, h2 + .vh"));
        Assert.Empty(slide.QuerySelectorAll(".it > [aria-hidden=true], .you[aria-hidden=true]"));
        Assert.Equal(new[] { "5", "1" }, LabelsIn(slide));
    }
}
