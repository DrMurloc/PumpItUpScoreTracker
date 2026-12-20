using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CoOpBoardCalculatorTests
{
    [Theory]
    [InlineData(812_000, PhoenixPlate.SuperbGame)]
    [InlineData(994_999, PhoenixPlate.SuperbGame)]
    [InlineData(995_000, PhoenixPlate.UltimateGame)]
    [InlineData(999_999, PhoenixPlate.UltimateGame)]
    [InlineData(1_000_000, PhoenixPlate.PerfectGame)]
    [Trait("Verifies", "RANKINGS-005")]
    public void PlatesInferFromScoreAlone(int score, PhoenixPlate expected)
    {
        Assert.Equal(expected, CoOpBoardCalculator.InferredPlate(PhoenixScore.From(score)));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-005")]
    public void TheBoardPricesAtTheMixesRealCoOpRatingScale()
    {
        var estimate = CoOpBoardCalculator.EstimateScoring(MixEnum.Phoenix2);
        var perfect = PhoenixScore.From(1_000_000);

        Assert.Equal(121.60, CoOpBoardCalculator.Rating(estimate, perfect), 2);
        Assert.Equal(CoOpBoardCalculator.Rating(estimate, perfect),
            ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, true)
                .GetScore(ChartType.CoOp, DifficultyLevel.From(2), perfect, PhoenixPlate.PerfectGame));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-005")]
    public void TheGradeAndPlateStepTogetherAcrossTheInferenceBoundary()
    {
        var estimate = CoOpBoardCalculator.EstimateScoring(MixEnum.Phoenix2);

        Assert.Equal(121.28, CoOpBoardCalculator.Rating(estimate, PhoenixScore.From(995_000)), 2);
        Assert.Equal(119.84, CoOpBoardCalculator.Rating(estimate, PhoenixScore.From(994_999)), 2);
    }

    [Fact]
    public void ThePhoenixBoardKeepsItsTwoThousandPerChartScale()
    {
        var estimate = CoOpBoardCalculator.EstimateScoring(MixEnum.Phoenix);
        Assert.Equal(3000, CoOpBoardCalculator.Rating(estimate, PhoenixScore.From(1_000_000)), 2);
    }

    [Fact]
    public void BuildingTheEstimateNeverLeaksIntoAFreshPoolConfig()
    {
        _ = CoOpBoardCalculator.EstimateScoring(MixEnum.Phoenix2);

        Assert.Equal(0.0,
            ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false)
                .ChartTypeModifiers[ChartType.CoOp]);
    }
}
