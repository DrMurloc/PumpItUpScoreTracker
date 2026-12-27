using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LineTests : ComponentTestBase
{
    [Theory]
    [Trait("Verifies", "WIRE-002")]
    [InlineData(LineKind.Picked, "picked")]
    [InlineData(LineKind.Shared, "shared")]
    [InlineData(LineKind.Careful, "careful")]
    [InlineData(LineKind.CouldBe, "could-be")]
    [InlineData(LineKind.Waiting, "waiting")]
    [InlineData(LineKind.Broken, "broken")]
    [InlineData(LineKind.Off, "off")]
    public void EachKindIsNamedForTheLookOfItInEverySize(LineKind kind, string name)
    {
        foreach (var isLarge in new[] { true, false })
            Assert.Equal(name, RenderComponent<Line>(p => p.Add(l => l.Kind, kind).Add(l => l.Large, isLarge)).Find(".piu-line").GetAttribute("data-wire"));
    }

    [Fact]
    [Trait("Verifies", "WIRE-001")]
    public void AloneItIsLeftOutForAScreenReaderAndItsWordsAndEndsNever()
    {
        var alone = RenderComponent<Line>();
        var said = RenderComponent<Line>(p => p.AddChildContent("Your session, at every import"));
        var between = RenderComponent<Line>(p => p.Add(l => l.From, "Players").Add(l => l.To, "PIU Scores"));
        var large = RenderComponent<Line>(p => p.Add(l => l.Large, true).Add(l => l.From, "PlayerOne").Add(l => l.To, "Set Planner").AddChildContent("scores"));

        Assert.Equal("true", alone.Find(".piu-line").GetAttribute("aria-hidden"));
        foreach (var (line, words) in new[] { (said, "Your session, at every import"), (between, "PlayersPIU Scores"), (large, "PlayerOnescoresSet Planner") })
            Assert.Equal((words, null), (line.Find(".piu-line").TextContent, line.Find(".piu-line").GetAttribute("aria-hidden")));
    }
}
