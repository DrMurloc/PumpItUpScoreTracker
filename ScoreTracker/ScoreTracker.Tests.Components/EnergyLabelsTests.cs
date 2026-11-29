using System.Linq;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class EnergyLabelsTests
{
    [Fact]
    [Trait("Verifies", "PMBPLAY-013")]
    public void TheOptionsAreOfferedSafeReadFirst()
    {
        Assert.Equal(new[] { Energy.Good, Energy.Great, Energy.TopOfMyGame }, EnergyLabels.Options);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-014")]
    public void GoodAndGreatAreKeyedApartFromTheJudgementsWithTheSameName()
    {
        var labels = EnergyLabels.Options.Select(EnergyLabels.Label).ToArray();

        Assert.Equal(new[] { "Energy: Good", "Energy: Great", "Top of my game" }, labels);
        Assert.DoesNotContain("Good", labels);
        Assert.DoesNotContain("Great", labels);
        Assert.All(EnergyLabels.Options, option => Assert.False(string.IsNullOrWhiteSpace(EnergyLabels.Hint(option))));
    }
}
