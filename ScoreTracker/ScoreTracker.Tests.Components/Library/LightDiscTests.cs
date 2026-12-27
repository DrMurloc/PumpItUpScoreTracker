using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LightDiscTests : ComponentTestBase
{
    [Fact]
    public void ItHoldsItsCountsItsSizeAndNoWords()
    {
        var disc = RenderComponent<LightDisc>(p => p.Add(d => d.Lights, 108).Add(d => d.Bright, 8).Add(d => d.Lit, 18).Add(d => d.Size, 44).Add(d => d.Earned, true)).Find("canvas");

        Assert.Equal(["108", "8", "18", "44", "", null], new[] { "data-lights", "data-bright", "data-lit", "data-size", "data-earned", "data-you" }.Select(disc.GetAttribute));
        Assert.Equal(("width:44px;height:44px", "true", ""), (disc.GetAttribute("style"), disc.GetAttribute("aria-hidden"), disc.TextContent));
    }
}
