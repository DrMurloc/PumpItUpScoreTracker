using System;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartTypeCategoryTests
{
    [Theory]
    [InlineData(ChartType.Single, ChartTypeCategory.Single)]
    [InlineData(ChartType.SinglePerformance, ChartTypeCategory.Single)]
    [InlineData(ChartType.Double, ChartTypeCategory.Double)]
    [InlineData(ChartType.DoublePerformance, ChartTypeCategory.Double)]
    [InlineData(ChartType.HalfDouble, ChartTypeCategory.Double)]
    [InlineData(ChartType.CoOp, ChartTypeCategory.CoOp)]
    [Trait("Verifies", "CATALOG-008")]
    public void EveryTypeCountsInOneFolder(ChartType type, ChartTypeCategory expected)
    {
        Assert.Equal(expected, type.Category());
        Assert.True(expected.Includes(type));
    }

    [Fact]
    public void EveryTypeIsListedUnderTheFolderItCountsIn()
    {
        foreach (var type in Enum.GetValues<ChartType>())
            Assert.Contains(type, type.Category().TypesIn());

        Assert.Equal(Enum.GetValues<ChartType>().Length,
            Enum.GetValues<ChartTypeCategory>().Sum(c => c.TypesIn().Count));
    }

    [Theory]
    [InlineData("Single", ChartTypeCategory.Single)]
    [InlineData("Double", ChartTypeCategory.Double)]
    [InlineData("CoOp", ChartTypeCategory.CoOp)]
    public void StoredChartTypeStringsStillParse(string stored, ChartTypeCategory expected)
    {
        Assert.True(Enum.TryParse<ChartTypeCategory>(stored, true, out var parsed));
        Assert.Equal(expected, parsed);
        Assert.Equal(stored, expected.ToString());
    }

    [Theory]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble)]
    [InlineData(MixEnum.Phoenix2, ChartType.Double)]
    [InlineData(MixEnum.RiseArcade, ChartType.Double)]
    [InlineData(MixEnum.Infinity, ChartType.Double)]
    public void AFolderAnswersTheTypeTheMixHasForIt(MixEnum mix, ChartType expected)
    {
        Assert.Equal(expected, ChartTypeCategory.Double.TypeOn(mix));
        Assert.Equal(ChartType.Single, ChartTypeCategory.Single.TypeOn(mix));
    }

    [Fact]
    public void AFolderTheMixDoesNotHaveFallsBackToItsHeadType()
    {
        Assert.Equal(ChartType.CoOp, ChartTypeCategory.CoOp.TypeOn(MixEnum.Rise));
    }

    [Theory]
    [InlineData("7")]
    [InlineData("-1")]
    [InlineData("HalfDouble")]
    [InlineData("")]
    [InlineData(null)]
    [Trait("Verifies", "TIERS-001")]
    public void AnUndefinedFolderDoesNotParse(string? text)
    {
        Assert.False(ChartTypeCategories.TryParse(text, out _));
    }

    [Theory]
    [InlineData("Double", ChartTypeCategory.Double)]
    [InlineData("coop", ChartTypeCategory.CoOp)]
    [Trait("Verifies", "TIERS-001")]
    public void ADefinedFolderStillParsesCaseInsensitively(string text, ChartTypeCategory expected)
    {
        Assert.True(ChartTypeCategories.TryParse(text, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Fact]
    public void AnUnknownTypeOrFolderRefusesToGuess()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((ChartType)99).Category());
        Assert.Throws<ArgumentOutOfRangeException>(() => ((ChartTypeCategory)99).HeadType());
        Assert.Throws<ArgumentOutOfRangeException>(() => ((ChartTypeCategory)99).GetShortHand());
    }

    [Theory]
    [InlineData(ChartTypeCategory.Single, "S")]
    [InlineData(ChartTypeCategory.Double, "D")]
    [InlineData(ChartTypeCategory.CoOp, "CoOp")]
    public void AFolderWearsItsTypesShorthand(ChartTypeCategory category, string expected)
    {
        Assert.Equal(expected, category.GetShortHand());
    }
}
