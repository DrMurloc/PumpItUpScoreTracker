using System;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PhoenixLetterGradeTests
{
    [Theory]
    [InlineData(899999, PhoenixLetterGrade.APlus, PhoenixLetterGrade.A)]
    [InlineData(900000, PhoenixLetterGrade.AA, PhoenixLetterGrade.APlus)]
    [InlineData(919999, PhoenixLetterGrade.AA, PhoenixLetterGrade.APlus)]
    [InlineData(925000, PhoenixLetterGrade.AAPlus, PhoenixLetterGrade.AA)]
    [InlineData(939999, PhoenixLetterGrade.AAPlus, PhoenixLetterGrade.AA)]
    [Trait("Verifies", "PSCALC-002")]
    public void ATierBoundariesGradeOneRungLowerOnPhoenix2(int score, PhoenixLetterGrade phoenix,
        PhoenixLetterGrade phoenix2)
    {
        Assert.Equal(phoenix, PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix));
        Assert.Equal(phoenix2, PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix2));
    }

    [Theory]
    [InlineData(950000, PhoenixLetterGrade.AAA)]
    [InlineData(960000, PhoenixLetterGrade.AAAPlus)]
    [InlineData(970000, PhoenixLetterGrade.S)]
    [InlineData(990000, PhoenixLetterGrade.SSS)]
    [InlineData(1000000, PhoenixLetterGrade.SSSPlus)]
    [Trait("Verifies", "PSCALC-002")]
    public void AaaAndAboveAreIdenticalAcrossMixes(int score, PhoenixLetterGrade expected)
    {
        Assert.Equal(expected, PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix));
        Assert.Equal(expected, PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix2));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-002")]
    public void TheSubAaaRecutSplitsNineHundredThousandByMix()
    {
        Assert.Equal(PhoenixLetterGrade.AA, PhoenixScore.From(900000).LetterGradeFor(MixEnum.Phoenix));
        Assert.Equal(PhoenixLetterGrade.APlus, PhoenixScore.From(900000).LetterGradeFor(MixEnum.Phoenix2));
    }

    [Theory]
    [InlineData(1000000, PhoenixLetterGrade.SSS)]
    [InlineData(990000, PhoenixLetterGrade.SSS)]
    [InlineData(989999, PhoenixLetterGrade.SS)]
    [InlineData(970000, PhoenixLetterGrade.SS)]
    [InlineData(969999, PhoenixLetterGrade.S)]
    [InlineData(950000, PhoenixLetterGrade.S)]
    [InlineData(949999, PhoenixLetterGrade.AA)]
    [InlineData(900000, PhoenixLetterGrade.AA)]
    [InlineData(899999, PhoenixLetterGrade.A)]
    [InlineData(750000, PhoenixLetterGrade.A)]
    [InlineData(749999, PhoenixLetterGrade.B)]
    [InlineData(650000, PhoenixLetterGrade.B)]
    [InlineData(550000, PhoenixLetterGrade.C)]
    [InlineData(549999, PhoenixLetterGrade.D)]
    [InlineData(500000, PhoenixLetterGrade.D)]
    [InlineData(499999, PhoenixLetterGrade.F)]
    [InlineData(0, PhoenixLetterGrade.F)]
    [Trait("Verifies", "PSCALC-002")]
    public void RiseGradesOnNineRungsWithNoPlusTiers(int score, PhoenixLetterGrade expected)
    {
        Assert.Equal(expected, PhoenixScore.From(score).LetterGradeFor(MixEnum.Rise));
    }

    [Theory]
    [InlineData(469066, PhoenixLetterGrade.F)]
    [InlineData(563324, PhoenixLetterGrade.C)]
    [InlineData(608610, PhoenixLetterGrade.C)]
    [InlineData(678406, PhoenixLetterGrade.B)]
    [InlineData(777366, PhoenixLetterGrade.A)]
    [Trait("Verifies", "PSCALC-002")]
    public void TheRiseLowFloorsReadEveryRecordedResultScreenTheWayTheGameDid(int score, PhoenixLetterGrade shown)
    {
        Assert.Equal(shown, PhoenixScore.From(score).LetterGradeFor(MixEnum.Rise));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-003")]
    public void TheRiseLadderHasExactlyTheNineGradesTheGameShows()
    {
        Assert.Equal(new[]
            {
                PhoenixLetterGrade.F, PhoenixLetterGrade.D, PhoenixLetterGrade.C, PhoenixLetterGrade.B,
                PhoenixLetterGrade.A, PhoenixLetterGrade.AA, PhoenixLetterGrade.S, PhoenixLetterGrade.SS,
                PhoenixLetterGrade.SSS
            },
            PhoenixLetterGradeHelperMethods.LadderFor(MixEnum.Rise));
        Assert.Equal(16, PhoenixLetterGradeHelperMethods.LadderFor(MixEnum.Phoenix).Count);
        Assert.Equal(16, PhoenixLetterGradeHelperMethods.LadderFor(MixEnum.RiseArcade).Count);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-002")]
    public void AGradeOffTheRiseLadderHasNoFloorThere()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PhoenixLetterGrade.SSSPlus.GetMinimumScoreFor(MixEnum.Rise));
        Assert.Throws<ArgumentOutOfRangeException>(() => PhoenixLetterGrade.AAA.GetMaximumScoreFor(MixEnum.Rise));
        Assert.Equal(1_000_000, (int)PhoenixLetterGrade.SSS.GetMaximumScoreFor(MixEnum.Rise));
        Assert.Equal(989_999, (int)PhoenixLetterGrade.SS.GetMaximumScoreFor(MixEnum.Rise));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-002")]
    public void Phoenix2FloorForAGradeResolvesBackToThatGrade()
    {
        foreach (var grade in System.Enum.GetValues<PhoenixLetterGrade>())
            Assert.Equal(grade, grade.GetMinimumScoreFor(MixEnum.Phoenix2).LetterGradeFor(MixEnum.Phoenix2));
    }
}
