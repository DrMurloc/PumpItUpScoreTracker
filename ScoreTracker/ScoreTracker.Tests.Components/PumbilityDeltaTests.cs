using Bunit;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilityDeltaTests : ComponentTestBase
{
    [Theory]
    [InlineData(137.06, "137")]
    [InlineData(10.99, "10")]
    [InlineData(1255.87, "1,255")]
    [InlineData(9.99, "9.9")]
    [InlineData(1.0, "1.0")]
    [InlineData(4.567, "4.5")]
    [InlineData(0.42, "0.42")]
    [InlineData(0.999, "0.99")]
    [InlineData(0.004, "0.00")]
    [Trait("Verifies", "RATING-015")]
    public void AGainShowsOnlyThePrecisionItsSizeNeeds(double value, string expected)
    {
        Assert.Equal(expected, PumbilityFormat.Gain(value));
    }

    [Fact]
    [Trait("Verifies", "RATING-015")]
    public void FloatNoiseDoesNotCostTheLastDigit()
    {
        Assert.Equal("0.40", PumbilityFormat.Gain(0.3999999999999773));
        Assert.Equal("430", PumbilityFormat.Gain(429.99999999999994));
    }

    [Theory]
    [InlineData(0.29, "0.29")]
    [InlineData(0.57, "0.57")]
    [InlineData(0.58, "0.58")]
    public void ScalingToARungDoesNotReintroduceTheNoiseItJustRemoved(double value, string expected)
    {
        Assert.Equal(expected, PumbilityFormat.Gain(value));
    }

    [Fact]
    public void AnOfficialDecimalIsNotRoundTrippedThroughADouble()
    {
        Assert.Equal("0.29", PumbilityFormat.Gain(0.29m));
        Assert.Equal("1,255", PumbilityFormat.Gain(1255.87m));
    }

    [Fact]
    [Trait("Verifies", "RATING-015")]
    public void TruncationIsAppliedToTheMagnitudeSoALossIsNotOverstated()
    {
        Assert.Equal(PumbilityFormat.Gain(0.5), PumbilityFormat.Gain(-0.5));
        Assert.Equal("137", PumbilityFormat.Gain(-137.06));
    }

    [Fact]
    public void TheComponentSignsTheNumberAndCarriesItsClass()
    {
        var cut = RenderComponent<PumbilityDelta>(p => p
            .Add(x => x.Value, 137.06)
            .Add(x => x.Class, "sbd-delta"));

        Assert.Equal("+137", cut.Find("span").TextContent);
        Assert.Contains("sbd-delta", cut.Find("span").ClassList);
    }

    [Fact]
    public void TheMarkerIsTheCallersChoice()
    {
        var cut = RenderComponent<PumbilityDelta>(p => p
            .Add(x => x.Value, 9.99)
            .Add(x => x.Marker, "▲"));

        Assert.Equal("▲9.9", cut.Find("span").TextContent);
    }
}
