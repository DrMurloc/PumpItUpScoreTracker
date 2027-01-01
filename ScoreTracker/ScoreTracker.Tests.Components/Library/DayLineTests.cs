using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DayLineTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "STATLIB-008")]
    public void ItsBarsAreDrawnAgainstItsOwnHighestDayAndAScreenReaderHearsOnHowMany()
    {
        var line = Line(0, 0.5, 2, 0.0001);

        Assert.Equal([.. Enumerable.Repeat("--all:0", 11), "--all:0.25", "--all:1", "--all:0.001"], line.FindAll(".piu-smallbars i").Select(bar => bar.GetAttribute("style")!.Split(';')[0]));
        Assert.Equal("On 3 of the last 14 days", line.Find("[role=img]").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "STATLIB-008")]
    public void ItOpensOnWhatIsBehindItAndOneThatHoldsOthersHasNoBarsOfItsOwn()
    {
        var line = RenderComponent<DayLine>(p => p.Add(l => l.Title, "3 things").Add(l => l.Open, true).AddChildContent("<p>What it means</p>").Add<DayLine>(l => l.Lines, one => one.Add(o => o.Title, "One of them").Add(o => o.Days, [1])));

        Assert.True(line.Find("details").HasAttribute("open"));
        Assert.Equal("What it means", line.Find("details > .inside").TextContent);
        Assert.Equal("One of them", line.Find("details > ul.piu-daylines > li summary b").TextContent);
        Assert.Single(line.FindAll(".piu-smallbars"));
    }

    private IRenderedComponent<DayLine> Line(params double[] days) => RenderComponent<DayLine>(p => p.Add(l => l.Title, "The printer was out of paper").Add(l => l.Days, days));
}
