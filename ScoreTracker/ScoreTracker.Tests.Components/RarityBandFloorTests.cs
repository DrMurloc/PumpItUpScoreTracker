using ScoreTracker.Components.Theming;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RarityBandFloorTests
{
    [Theory]
    [InlineData(RarityBand.Silver)]
    [InlineData(RarityBand.Emerald)]
    [InlineData(RarityBand.Gold)]
    [InlineData(RarityBand.Sapphire)]
    [InlineData(RarityBand.Prism)]
    [Trait("Verifies", "THEME-006")]
    public void EveryBandStartsExactlyAtItsFloor(RarityBand band)
    {
        var floor = ThemeScales.FloorOf(band);

        Assert.Equal(band, ThemeScales.BandFor(floor));
        Assert.Equal(band - 1, ThemeScales.BandFor(floor - 1e-9));
    }

    [Fact]
    [Trait("Verifies", "THEME-006")]
    public void CommonStartsAtZero()
    {
        Assert.Equal(0.0, ThemeScales.FloorOf(RarityBand.Common));
        Assert.Equal(RarityBand.Common, ThemeScales.BandFor(0));
    }
}
