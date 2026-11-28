using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ExpectedPlateForScoreTests
{
    [Theory]
    [InlineData(850_000, PhoenixPlate.FairGame)]
    [InlineData(963_999, PhoenixPlate.FairGame)]
    [InlineData(964_000, PhoenixPlate.TalentedGame)]
    [InlineData(971_999, PhoenixPlate.TalentedGame)]
    [InlineData(972_000, PhoenixPlate.MarvelousGame)]
    [InlineData(995_999, PhoenixPlate.MarvelousGame)]
    [InlineData(996_000, PhoenixPlate.UltimateGame)]
    [InlineData(999_999, PhoenixPlate.UltimateGame)]
    [InlineData(1_000_000, PhoenixPlate.PerfectGame)]
    public void ExpectedPlateFollowsTheCalibratedBands(int score, PhoenixPlate expected)
    {
        Assert.Equal(expected, ScoringConfiguration.ExpectedPlateForScore(score));
    }

    [Fact]
    public void ExpectationNeverEmitsMinorityPlates()
    {
        for (var score = 850_000; score <= 1_000_000; score += 1_000)
        {
            var plate = ScoringConfiguration.ExpectedPlateForScore(score);
            Assert.NotEqual(PhoenixPlate.SuperbGame, plate);
            Assert.NotEqual(PhoenixPlate.ExtremeGame, plate);
            Assert.NotEqual(PhoenixPlate.RoughGame, plate);
        }
    }
}
