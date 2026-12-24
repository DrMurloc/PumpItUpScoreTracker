using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PageFrameTests : ComponentTestBase
{
    [Theory]
    [InlineData(Width.Normal, null)]
    [InlineData(Width.Narrow, "narrow")]
    [InlineData(Width.Full, "full")]
    public void ThePageStandsInItAndItsFootUnderIt(Width width, string? drawn)
    {
        var frame = RenderComponent<PageFrame>(p => p.Add(f => f.Width, width).AddChildContent("<h1>Charts</h1>").Add(f => f.Foot, "<nav>Dock</nav>"));

        Assert.Equal(drawn, frame.Find(".piu-page").GetAttribute("data-width"));
        Assert.Equal("Charts", frame.Find(".piu-page > .in > h1").TextContent);
        Assert.Equal("Dock", frame.Find(".piu-page > .in + nav").TextContent);
    }
}
