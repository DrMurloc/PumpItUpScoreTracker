using Bunit;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class BorderLegendTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "FSTATS-007")]
    [Trait("Verifies", "TIERS-015")]
    public void AllThreeBordersArePrintedByDefault()
    {
        var cut = RenderComponent<BorderLegend>();

        Assert.Equal(3, cut.FindAll(".border-legend-item").Count);
        Assert.Single(cut.FindAll(".border-legend-swatch.tier-chart-card-other-mix"));
    }

    [Fact]
    [Trait("Verifies", "FSTATS-007")]
    [Trait("Verifies", "TIERS-012")]
    public void HidingCrossMixPassesDropsItsLegendItemAndLeavesTheOtherTwo()
    {
        var cut = RenderComponent<BorderLegend>(p => p.Add(x => x.ShowOtherMix, false));

        Assert.Equal(2, cut.FindAll(".border-legend-item").Count);
        Assert.Empty(cut.FindAll(".border-legend-swatch.tier-chart-card-other-mix"));
        Assert.Single(cut.FindAll(".border-legend-swatch.tier-chart-card-pass"));
        Assert.Single(cut.FindAll(".border-legend-swatch.tier-chart-card-todo"));
    }
}
