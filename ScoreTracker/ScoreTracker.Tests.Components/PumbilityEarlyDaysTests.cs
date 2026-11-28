using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilityEarlyDaysTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(99)]
    [Trait("Verifies", "PMBTL-009")]
    public void ACommunityPumbilityListOfFewPoolsSaysSo(int pools)
    {
        Assert.True(PumbilityEarlyDays.Applies(false, "PUMBILITY", pools));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(2_400)]
    [Trait("Verifies", "PMBTL-009")]
    public void APopulationAtTheCutoffOrAboveSaysNothing(int pools)
    {
        Assert.False(PumbilityEarlyDays.Applies(false, "PUMBILITY", pools));
    }

    [Fact]
    [Trait("Verifies", "PMBTL-009")]
    public void NoPoolsAtAllIsAnEmptyListNotAThinOne()
    {
        Assert.False(PumbilityEarlyDays.Applies(false, "PUMBILITY", 0));
    }

    [Theory]
    [InlineData(true, "PUMBILITY")]
    [InlineData(false, "Pass")]
    [InlineData(false, "Score")]
    public void OnlyTheCommunityPumbilityListCountsPools(bool personalized, string lens)
    {
        Assert.False(PumbilityEarlyDays.Applies(personalized, lens, 8));
    }
}
