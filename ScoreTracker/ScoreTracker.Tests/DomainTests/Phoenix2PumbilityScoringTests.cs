using System;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class Phoenix2PumbilityScoringTests
{
    private static ScoringConfiguration Scoring()
    {
        return ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
    }

    private static double Contribution(ChartType type, int level, PhoenixLetterGrade grade, PhoenixPlate plate)
    {
        return Scoring().GetScore(type, DifficultyLevel.From(level),
            grade.GetMinimumScoreFor(MixEnum.Phoenix2), plate);
    }

    [Theory]
    [InlineData(ChartType.Single, 14, PhoenixLetterGrade.A, PhoenixPlate.TalentedGame, 263.22)]
    [InlineData(ChartType.Single, 17, PhoenixLetterGrade.AAPlus, PhoenixPlate.FairGame, 306.24)]
    [InlineData(ChartType.Single, 17, PhoenixLetterGrade.SSPlus, PhoenixPlate.MarvelousGame, 326.92)]
    [InlineData(ChartType.Single, 17, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 329.12)]
    [InlineData(ChartType.Single, 18, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 336.60)]
    [InlineData(ChartType.Single, 20, PhoenixLetterGrade.S, PhoenixPlate.MarvelousGame, 342.16)]
    [InlineData(ChartType.Single, 20, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 351.56)]
    [InlineData(ChartType.Single, 21, PhoenixLetterGrade.SS, PhoenixPlate.MarvelousGame, 354.24)]
    [InlineData(ChartType.Single, 16, PhoenixLetterGrade.SSPlus, PhoenixPlate.MarvelousGame, 319.49)]
    [InlineData(ChartType.Single, 18, PhoenixLetterGrade.SSSPlus, PhoenixPlate.SuperbGame, 339.30)]
    [InlineData(ChartType.Single, 19, PhoenixLetterGrade.S, PhoenixPlate.MarvelousGame, 334.88)]
    [InlineData(ChartType.Single, 19, PhoenixLetterGrade.SPlus, PhoenixPlate.MarvelousGame, 337.18)]
    [InlineData(ChartType.Single, 19, PhoenixLetterGrade.SSSPlus, PhoenixPlate.SuperbGame, 346.84)]
    [InlineData(ChartType.Single, 21, PhoenixLetterGrade.AAA, PhoenixPlate.MarvelousGame, 339.84)]
    [InlineData(ChartType.Single, 21, PhoenixLetterGrade.AAAPlus, PhoenixPlate.TalentedGame, 344.16)]
    [InlineData(ChartType.Single, 21, PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 361.44)]
    [InlineData(ChartType.Single, 21, PhoenixLetterGrade.SSSPlus, PhoenixPlate.SuperbGame, 361.92)]
    [InlineData(ChartType.Single, 22, PhoenixLetterGrade.SPlus, PhoenixPlate.TalentedGame, 358.68)]
    [InlineData(ChartType.Single, 22, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 366.52)]
    [InlineData(ChartType.Single, 22, PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 368.97)]
    [InlineData(ChartType.Single, 23, PhoenixLetterGrade.AAA, PhoenixPlate.FairGame, 353.00)]
    [InlineData(ChartType.Single, 23, PhoenixLetterGrade.SS, PhoenixPlate.TalentedGame, 368.50)]
    [InlineData(ChartType.Single, 23, PhoenixLetterGrade.SS, PhoenixPlate.MarvelousGame, 369.00)]
    [InlineData(ChartType.Single, 23, PhoenixLetterGrade.SSPlus, PhoenixPlate.MarvelousGame, 371.50)]
    [InlineData(ChartType.Single, 23, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 374.00)]
    [InlineData(ChartType.Single, 24, PhoenixLetterGrade.AAA, PhoenixPlate.TalentedGame, 367.64)]
    [InlineData(ChartType.Single, 24, PhoenixLetterGrade.AAAPlus, PhoenixPlate.TalentedGame, 372.84)]
    [InlineData(ChartType.Single, 24, PhoenixLetterGrade.SPlus, PhoenixPlate.TalentedGame, 380.64)]
    [InlineData(ChartType.Single, 24, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 388.96)]
    [InlineData(ChartType.Single, 20, PhoenixLetterGrade.SSSPlus, PhoenixPlate.ExtremeGame, 355.79)]
    [InlineData(ChartType.Single, 19, PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 348.91)]
    [InlineData(ChartType.Double, 12, PhoenixLetterGrade.SSSPlus, PhoenixPlate.PerfectGame, 288.80)]
    [InlineData(ChartType.Double, 17, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 321.64)]
    [InlineData(ChartType.Double, 21, PhoenixLetterGrade.SS, PhoenixPlate.RoughGame, 345.45)]
    [InlineData(ChartType.Double, 21, PhoenixLetterGrade.SSPlus, PhoenixPlate.TalentedGame, 348.74)]
    [InlineData(ChartType.Double, 16, PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 318.36)]
    [InlineData(ChartType.Double, 17, PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 323.79)]
    [InlineData(ChartType.Double, 17, PhoenixLetterGrade.SSSPlus, PhoenixPlate.ExtremeGame, 325.08)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SS, PhoenixPlate.TalentedGame, 324.28)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SS, PhoenixPlate.MarvelousGame, 324.72)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 329.12)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 331.32)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SSSPlus, PhoenixPlate.SuperbGame, 331.76)]
    [InlineData(ChartType.Double, 18, PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 333.52)]
    [InlineData(ChartType.Double, 22, PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 361.44)]
    [InlineData(ChartType.Double, 23, PhoenixLetterGrade.S, PhoenixPlate.TalentedGame, 356.23)]
    [InlineData(ChartType.Double, 23, PhoenixLetterGrade.SPlus, PhoenixPlate.FairGame, 358.19)]
    [InlineData(ChartType.Double, 23, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 366.52)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.AA, PhoenixPlate.RoughGame, 342.50)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.S, PhoenixPlate.RoughGame, 362.50)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SPlus, PhoenixPlate.FairGame, 365.50)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SPlus, PhoenixPlate.TalentedGame, 366.00)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SS, PhoenixPlate.TalentedGame, 368.50)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SS, PhoenixPlate.MarvelousGame, 369.00)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 374.00)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.SSSPlus, PhoenixPlate.SuperbGame, 377.00)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.AAA, PhoenixPlate.RoughGame, 366.60)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.AAA, PhoenixPlate.FairGame, 367.12)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.AAAPlus, PhoenixPlate.FairGame, 372.32)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.SS, PhoenixPlate.MarvelousGame, 383.76)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.SSPlus, PhoenixPlate.MarvelousGame, 386.36)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.APlus, PhoenixPlate.FairGame, 351.52)]
    [InlineData(ChartType.Double, 24, PhoenixLetterGrade.A, PhoenixPlate.MarvelousGame, 326.50)]
    [InlineData(ChartType.Double, 25, PhoenixLetterGrade.A, PhoenixPlate.RoughGame, 338.00)]
    [InlineData(ChartType.Double, 26, PhoenixLetterGrade.A, PhoenixPlate.FairGame, 351.54)]
    [InlineData(ChartType.Double, 27, PhoenixLetterGrade.A, PhoenixPlate.FairGame, 364.56)]
    [InlineData(ChartType.Single, 18, PhoenixLetterGrade.B, PhoenixPlate.FairGame, 270.45)]
    [InlineData(ChartType.Single, 18, PhoenixLetterGrade.B, PhoenixPlate.RoughGame, 270.00)]
    [InlineData(ChartType.Single, 15, PhoenixLetterGrade.D, PhoenixPlate.MarvelousGame, 211.26)]
    [InlineData(ChartType.Single, 18, PhoenixLetterGrade.C, PhoenixPlate.FairGame, 247.95)]
    [InlineData(ChartType.Single, 15, PhoenixLetterGrade.C, PhoenixPlate.TalentedGame, 231.84)]
    [InlineData(ChartType.Single, 12, PhoenixLetterGrade.C, PhoenixPlate.TalentedGame, 215.28)]
    [InlineData(ChartType.Double, 12, PhoenixLetterGrade.C, PhoenixPlate.MarvelousGame, 229.14)]
    [InlineData(ChartType.Double, 10, PhoenixLetterGrade.C, PhoenixPlate.MarvelousGame, 217.08)]
    [InlineData(ChartType.Double, 10, PhoenixLetterGrade.D, PhoenixPlate.MarvelousGame, 199.08)]
    [InlineData(ChartType.Double, 10, PhoenixLetterGrade.B, PhoenixPlate.ExtremeGame, 227.16)]
    [InlineData(ChartType.Single, 12, PhoenixLetterGrade.F, PhoenixPlate.MarvelousGame, 176.67)]
    [InlineData(ChartType.Single, 11, PhoenixLetterGrade.C, PhoenixPlate.TalentedGame, 209.76)]
    [InlineData(ChartType.Double, 10, PhoenixLetterGrade.F, PhoenixPlate.SuperbGame, 181.44)]
    [Trait("Verifies", "PMBCALC-001")]
    public void MatchesRealPerChartPumbilityObservedOnTheLiveSite(ChartType type, int level,
        PhoenixLetterGrade grade, PhoenixPlate plate, double expected)
    {
        Assert.Equal(expected, Contribution(type, level, grade, plate), 2);
    }

    [Theory]
    [InlineData(PhoenixLetterGrade.SSSPlus, PhoenixPlate.ExtremeGame, 0.002)]
    [InlineData(PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 0.001)]
    [InlineData(PhoenixLetterGrade.AA, PhoenixPlate.RoughGame, -0.01)]
    [InlineData(PhoenixLetterGrade.APlus, PhoenixPlate.RoughGame, -0.02)]
    [InlineData(PhoenixLetterGrade.A, PhoenixPlate.RoughGame, -0.02)]
    [InlineData(PhoenixLetterGrade.B, PhoenixPlate.RoughGame, -0.05)]
    [InlineData(PhoenixLetterGrade.C, PhoenixPlate.RoughGame, -0.10)]
    [InlineData(PhoenixLetterGrade.D, PhoenixPlate.RoughGame, -0.10)]
    [InlineData(PhoenixLetterGrade.F, PhoenixPlate.RoughGame, -0.10)]
    [Trait("Verifies", "PMBCALC-002")]
    [Trait("Verifies", "PMBCALC-003")]
    public void SinglesAndDoublesPriceTheSplitCellsDifferently(PhoenixLetterGrade grade, PhoenixPlate plate,
        double expectedGapPerBasePoint)
    {
        const int doublesLevel = 20;
        var expectedBase = ScoringConfiguration.Phoenix2BaseRating(DifficultyLevel.From(doublesLevel));

        var singles = Contribution(ChartType.Single, doublesLevel - 1, grade, plate);
        var doubles = Contribution(ChartType.Double, doublesLevel, grade, plate);

        Assert.Equal(expectedGapPerBasePoint * expectedBase, singles - doubles, 2);
    }

    [Theory]
    [InlineData(ChartType.Single)]
    [InlineData(ChartType.Double)]
    [Trait("Verifies", "PMBCALC-001")]
    public void ThePricedBaseAgreesWithWhatTheFormulaActuallyCharges(ChartType type)
    {
        for (var level = 10; level <= (int)DifficultyLevel.Max; level++)
        {
            var priced = ScoringConfiguration.Phoenix2PricedBase(type, DifficultyLevel.From(level));

            var viaFormula = Contribution(type, level, PhoenixLetterGrade.SSSPlus, PhoenixPlate.RoughGame) / 1.50;
            Assert.Equal(viaFormula, priced, 6);
        }
    }

    [Theory]
    [InlineData(16, 210)]
    [InlineData(20, 230)]
    [InlineData(23, 245)]
    [InlineData(24, 250)]
    [InlineData(25, 260)]
    [InlineData(26, 270)]
    [InlineData(28, 290)]
    [InlineData(29, 300)]
    [Trait("Verifies", "PMBCALC-001")]
    public void BaseValueGrowsFivePerLevelAndDoublesAboveTwentyFour(int level, int expectedBase)
    {
        Assert.Equal(expectedBase, ScoringConfiguration.Phoenix2BaseRating(DifficultyLevel.From(level)));
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-002")]
    public void PerfectGameKeepsTheGradeMultiplierAndAddsThePlateBonus()
    {
        var result = Scoring().GetScore(ChartType.Single, DifficultyLevel.From(20),
            PhoenixScore.From(1_000_000), PhoenixPlate.PerfectGame);
        Assert.Equal(235 * 1.52, result, 2);
    }

    [Theory]
    [InlineData(ChartType.Single, 9)]
    [InlineData(ChartType.Single, 5)]
    [InlineData(ChartType.Double, 9)]
    [Trait("Verifies", "PMBCALC-004")]
    public void ChartsBelowLevelTenNeverContribute(ChartType type, int level)
    {
        var result = Scoring().GetScore(type, DifficultyLevel.From(level),
            PhoenixScore.From(998_170), PhoenixPlate.UltimateGame);
        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData(ChartType.Single, 20, PhoenixPlate.RoughGame, 0.90)]
    [InlineData(ChartType.Single, 24, PhoenixPlate.MarvelousGame, 0.906)]
    [InlineData(ChartType.Double, 20, PhoenixPlate.UltimateGame, 1.016)]
    [InlineData(ChartType.Double, 12, PhoenixPlate.FairGame, 1.002)]
    [Trait("Verifies", "PMBCALC-002")]
    public void PassingFsPriceAsTheBottomRungNotAnExclusion(ChartType type, int level,
        PhoenixPlate plate, double expectedMultiplier)
    {
        var pricedBase = ScoringConfiguration.Phoenix2PricedBase(type, DifficultyLevel.From(level));

        var result = Scoring().GetScore(type, DifficultyLevel.From(level),
            PhoenixScore.From(271_620), plate);

        Assert.Equal(pricedBase * expectedMultiplier, result, 2);
    }

    [Theory]
    [InlineData(28, 290)]
    [InlineData(29, 300)]
    public void TheTopOfTheBaseCurveIsExtrapolatedNotMeasured(int level, double extrapolatedBase)
    {
        Assert.Equal(extrapolatedBase,
            ScoringConfiguration.Phoenix2BaseRating(DifficultyLevel.From(level)), 2);
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-004")]
    public void BrokenPlaysNeverContribute()
    {
        var result = Scoring().GetScore(ChartType.Single, DifficultyLevel.From(24),
            PhoenixScore.From(995_000), PhoenixPlate.RoughGame, isBroken: true);
        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData(ChartType.CoOp)]
    [InlineData(ChartType.SinglePerformance)]
    [InlineData(ChartType.DoublePerformance)]
    [Trait("Verifies", "PMBCALC-004")]
    public void ExcludedChartTypesNeverContribute(ChartType type)
    {
        var result = Scoring().GetScore(type, DifficultyLevel.From(20),
            PhoenixScore.From(995_000), PhoenixPlate.PerfectGame);
        Assert.Equal(0, result);
    }

    private static ScoringConfiguration CoOpScoring()
    {
        return ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, true);
    }

    [Theory]
    [InlineData(PhoenixLetterGrade.AAPlus, PhoenixPlate.RoughGame, 111.20)]
    [InlineData(PhoenixLetterGrade.AAAPlus, PhoenixPlate.RoughGame, 114.40)]
    [InlineData(PhoenixLetterGrade.S, PhoenixPlate.RoughGame, 116.00)]
    [InlineData(PhoenixLetterGrade.S, PhoenixPlate.TalentedGame, 116.32)]
    [InlineData(PhoenixLetterGrade.SPlus, PhoenixPlate.FairGame, 116.96)]
    [InlineData(PhoenixLetterGrade.SPlus, PhoenixPlate.TalentedGame, 117.12)]
    [InlineData(PhoenixLetterGrade.SSS, PhoenixPlate.TalentedGame, 119.52)]
    [InlineData(PhoenixLetterGrade.SSS, PhoenixPlate.MarvelousGame, 119.68)]
    [InlineData(PhoenixLetterGrade.SSSPlus, PhoenixPlate.MarvelousGame, 120.48)]
    [InlineData(PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 121.28)]
    public void CoOpPricesAtEightyTimesGradePlusPlateWhenAskedFor(PhoenixLetterGrade grade, PhoenixPlate plate,
        double expected)
    {
        var result = CoOpScoring().GetScore(ChartType.CoOp, DifficultyLevel.From(2),
            grade.GetMinimumScoreFor(MixEnum.Phoenix2), plate);
        Assert.Equal(expected, result, 2);
    }

    [Fact]
    public void CoOpBaseIsFlatAcrossPlayerCounts()
    {
        var duo = CoOpScoring().GetScore(ChartType.CoOp, DifficultyLevel.From(2), PhoenixScore.From(1_000_000),
            PhoenixPlate.PerfectGame);
        var quintet = CoOpScoring().GetScore(ChartType.CoOp, DifficultyLevel.From(5), PhoenixScore.From(1_000_000),
            PhoenixPlate.PerfectGame);
        Assert.Equal(121.60, duo, 2);
        Assert.Equal(duo, quintet);
    }

    [Fact]
    public void CoOpIsNotSwallowedByTheSubTenRule()
    {
        Assert.Equal(0, Scoring().GetScore(ChartType.Double, DifficultyLevel.From(5), PhoenixScore.From(995_000),
            PhoenixPlate.PerfectGame));
        Assert.True(CoOpScoring().GetScore(ChartType.CoOp, DifficultyLevel.From(5), PhoenixScore.From(995_000),
            PhoenixPlate.PerfectGame) > 0);
    }

    [Fact]
    public void ABrokenCoOpPlayContributesNothing()
    {
        var result = CoOpScoring().GetScore(ChartType.CoOp, DifficultyLevel.From(2), PhoenixScore.From(966_486),
            PhoenixPlate.RoughGame, isBroken: true);
        Assert.Equal(0, result);
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-004")]
    public void CoOpStaysOutOfThePoolsWhenTheCallerDoesNotAskForIt()
    {
        var result = Scoring().GetScore(ChartType.CoOp, DifficultyLevel.From(2), PhoenixScore.From(1_000_000),
            PhoenixPlate.PerfectGame);
        Assert.Equal(0, result);
    }

    [Fact]
    public void CoOpDecomposesIntoPartsThatSumToItsContribution()
    {
        var chart = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).WithMix(MixEnum.Phoenix2).Build();
        var scoring = CoOpScoring();
        var parts = scoring.Decompose(chart, PhoenixScore.From(985_000), PhoenixPlate.RoughGame, false);
        var total = scoring.GetScore(chart, PhoenixScore.From(985_000), PhoenixPlate.RoughGame, false);
        Assert.Equal(118.40, total, 2);
        Assert.Equal(total, parts.Total, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-001")]
    public void MixesWithoutAPumbilityFormulaThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ScoringConfiguration.PumbilityScoring(MixEnum.XX, false));
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-001")]
    public void PhoenixArmKeepsTheHistoricalFormulaByteIdentical()
    {
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false);

        foreach (var level in new[] { 10, 18, 22, 26 })
        foreach (var score in new[] { 830_000, 926_000, 972_000 })
            Assert.Equal(
                DifficultyLevel.From(level).BaseRating *
                PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix).GetModifier(),
                scoring.GetScore(DifficultyLevel.From(level), PhoenixScore.From(score)), 5);

        Assert.Equal(0, ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false)
            .GetScore(ChartType.CoOp, DifficultyLevel.From(10), PhoenixScore.From(950_000),
                PhoenixPlate.RoughGame));
        Assert.True(ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, true)
                        .GetScore(ChartType.CoOp, DifficultyLevel.From(10), PhoenixScore.From(950_000),
                            PhoenixPlate.RoughGame) > 0);
    }
}
