using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BoardRowPricingTests
{
    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public void Phoenix2PricesASingleOneLevelUpTheCurveAtTheInferredPlate()
    {
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

        Assert.Equal(260 * 1.496, BoardRowPricing.Price(scoring, ChartType.Single, 24, 990_000), 6);
        Assert.Equal(250 * 1.496, BoardRowPricing.Price(scoring, ChartType.Double, 24, 990_000), 6);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-010")]
    public void PhoenixPricesBothTypesAlike()
    {
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false);

        Assert.Equal(BoardRowPricing.Price(scoring, ChartType.Single, 24, 990_000),
            BoardRowPricing.Price(scoring, ChartType.Double, 24, 990_000), 6);
    }

    [Theory]
    [InlineData("Single", ChartType.Single)]
    [InlineData("Double", ChartType.Double)]
    [InlineData("CoOp", ChartType.CoOp)]
    public void ATypeReadsTheSweepsSpelling(string written, ChartType expected)
    {
        Assert.Equal(expected, BoardRowPricing.TypeOf(written));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Triple")]
    [InlineData("7")]
    [Trait("Verifies", "RANKINGS-010")]
    public void ARowThatNamesNoTypeHasNone(string? written)
    {
        Assert.Null(BoardRowPricing.TypeOf(written));
    }
}
