using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class StageBreakCauseSolverTests
{
    [Fact]
    public void IoliteSkyRunEndingJustUnderTheSSSPlusFloorNamesThatGradeAndNoPlate()
    {
        var cause = StageBreakCauseSolver.Solve(806, 1, 0, 0, 4, 1000, 21, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
        Assert.Null(cause.PassPlate);
    }

    [Fact]
    public void TheSameChartWithFewerNotesJudgedStillNamesSSSPlus()
    {
        var cause = StageBreakCauseSolver.Solve(456, 0, 0, 0, 3, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void ARunEndingOnItsFirstGreatNamesPerfectGame()
    {
        var cause = StageBreakCauseSolver.Solve(859, 1, 0, 0, 0, 1119, 20, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixPlate.PerfectGame, cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void ARunCanNameBothAPlateAndAGrade()
    {
        var cause = StageBreakCauseSolver.Solve(877, 9, 0, 0, 1, 1000, 23, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.UltimateGame, cause.PassPlate);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void AFirstMissWithNoBadsBeforeItNamesExtremeGameRatherThanSuperbGame()
    {
        var cause = StageBreakCauseSolver.Solve(900, 5, 2, 0, 1, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.ExtremeGame, cause.PassPlate);
    }

    [Fact]
    public void ARunThatBledOutOverSixtyMissesIsLeftAlone()
    {
        var cause = StageBreakCauseSolver.Solve(451, 5, 2, 1, 61, 1100, 21, MixEnum.Phoenix2);

        Assert.False(cause.IsNonLifebarBreak);
        Assert.Null(cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void AMessyRunWithBadsAndMissesIsLeftAlone()
    {
        var cause = StageBreakCauseSolver.Solve(666, 62, 39, 27, 61, 1000, 21, MixEnum.Phoenix2);

        Assert.False(cause.IsNonLifebarBreak);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void ARunThatEndedSevenPerfectNotesInIsFlaggedButNotNamed()
    {
        var cause = StageBreakCauseSolver.Solve(7, 0, 0, 0, 0, 1092, 17, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.False(cause.IsNamed);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void AChartWithNoKnownLevelMakesNoClaimAtAll()
    {
        var cause = StageBreakCauseSolver.Solve(806, 1, 0, 0, 4, 1000, null, MixEnum.Phoenix2);

        Assert.False(cause.IsNonLifebarBreak);
        Assert.False(cause.IsNamed);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void AChartWithNoNoteCountStillNamesAPlateButNeverAGrade()
    {
        var cause = StageBreakCauseSolver.Solve(859, 1, 0, 0, 0, null, 20, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixPlate.PerfectGame, cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    public void AMissThatCutsTheComboNamesTheGradeTheRunFellMoreThanANotePast()
    {
        var cause = StageBreakCauseSolver.Solve(700, 4, 0, 0, 8, 1000, 26, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSS, cause.PassGrade);
    }

    [Fact]
    public void AShortRunWhoseDamageCanHideAmongTheHealsIsLeftAlone()
    {
        var cause = StageBreakCauseSolver.Solve(60, 0, 0, 4, 3, 67, 15, MixEnum.Phoenix2);

        Assert.False(cause.IsNonLifebarBreak);
        Assert.False(cause.IsNamed);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void SixMissesThatLeaveLifeUnderTheCruellestOrderingAreNotALifebarDeath()
    {
        var cause = StageBreakCauseSolver.Solve(115, 0, 0, 0, 6, 1000, 24, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixPlate.MarvelousGame, cause.PassPlate);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    public void AnySliverOfLifeLeftIsStillProofTheBarDidNotEmpty()
    {
        var cause = StageBreakCauseSolver.Solve(700, 4, 0, 0, 16, 1000, 26, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SS, cause.PassGrade);
    }

    [Fact]
    public void AnSSSPlusBreakWhoseMissesSplitTheComboIsNamed()
    {
        var cause = StageBreakCauseSolver.Solve(920, 4, 0, 0, 3, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
        Assert.Null(cause.PassPlate);
    }

    [Fact]
    public void ALateGreatCanCrossTheLineAMidRunMissLeftTheRunOn()
    {
        var cause = StageBreakCauseSolver.Solve(791, 6, 0, 0, 1, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.UltimateGame, cause.PassPlate);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    public void TheGuessNamesOnlyALineTheRunCouldHaveCrossed()
    {
        var cause = StageBreakCauseSolver.Solve(899, 25, 0, 0, 1, 1400, 22, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.UltimateGame, cause.PassPlate);
        Assert.Equal(PhoenixLetterGrade.SSS, cause.PassGrade);
    }

    [Fact]
    public void AGradeAlreadyGoneBeforeTheLastJudgementIsNotNamed()
    {
        var cause = StageBreakCauseSolver.Solve(223, 11, 1, 0, 0, 852, 15, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.UltimateGame, cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    public void APlateRunNamesNoGradeItCouldNotHaveCrossed()
    {
        var cause = StageBreakCauseSolver.Solve(391, 8, 0, 1, 6, 880, 20, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.MarvelousGame, cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void TwoCrossableLinesAreSettledByEvenlySpreadBreaks()
    {
        var cause = StageBreakCauseSolver.Solve(900, 0, 0, 0, 6, 1000, 26, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSS, cause.PassGrade);
    }

    [Fact]
    public void AnEarlySSSPlusBreakIsFlaggedWithFewHealsBehindIt()
    {
        var cause = StageBreakCauseSolver.Solve(91, 0, 0, 0, 5, 1000, 21, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    public void AnEarlySSSBreakIsFlaggedWithFewHealsBehindIt()
    {
        var cause = StageBreakCauseSolver.Solve(104, 7, 2, 0, 5, 904, 21, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSS, cause.PassGrade);
    }

    [Fact]
    public void TheMissCountPlatesAreNamedAtTheirOwnThresholds()
    {
        var marvelous = StageBreakCauseSolver.Solve(900, 0, 0, 0, 6, 1000, 26, MixEnum.Phoenix2);
        var talented = StageBreakCauseSolver.Solve(900, 0, 0, 0, 11, 1000, 26, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.MarvelousGame, marvelous.PassPlate);
        Assert.Equal(PhoenixPlate.TalentedGame, talented.PassPlate);
    }

    [Fact]
    public void AGoodsHeavyBreakNamesTheFloorItsLastGoodCrossed()
    {
        var cause = StageBreakCauseSolver.Solve(500, 0, 100, 0, 0, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.AA, cause.PassGrade);
    }

    [Fact]
    public void APhoenixOneBreakIsSolvedTheSameWay()
    {
        var cause = StageBreakCauseSolver.Solve(806, 1, 0, 0, 4, 1000, 21, MixEnum.Phoenix);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
    }

    [Fact]
    public void APhoenixOneWalkOffIsStillAWalkOff()
    {
        var cause = StageBreakCauseSolver.Solve(500, 10, 5, 3, 51, null, null, MixEnum.Phoenix);

        Assert.True(cause.IsWalkOff);
    }

    [Fact]
    public void AGoodHoldsTheComboSoAGoodsOnlyBreakNamesNoGradeItCouldStillReach()
    {
        var cause = StageBreakCauseSolver.Solve(500, 0, 98, 0, 0, 1000, 21, MixEnum.Phoenix2);

        Assert.True(cause.IsNonLifebarBreak);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void FiftyOneMissesIsAWalkOffEvenWithNothingElseKnown()
    {
        var cause = StageBreakCauseSolver.Solve(500, 10, 5, 3, 51, null, null, MixEnum.Phoenix2);

        Assert.True(cause.IsWalkOff);
        Assert.False(cause.IsNonLifebarBreak);
        Assert.Null(cause.PassPlate);
        Assert.Null(cause.PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void FiftyMissesStaysBelowTheWall()
    {
        var cause = StageBreakCauseSolver.Solve(500, 10, 5, 3, 50, null, null, MixEnum.Phoenix2);

        Assert.False(cause.IsWalkOff);
        Assert.Equal(StageBreakCause.Unattributed, cause);
    }

    [Fact]
    public void AMissThatCutsTheComboCanTakeARunMoreThanOneNotePastALine()
    {
        var crossable = StageBreakCauseSolver.CrossableGrades(593, 14, 0, 0, 3, 904, MixEnum.Phoenix2);

        Assert.Equal(new[] { PhoenixLetterGrade.SSS }, crossable);
    }

    [Fact]
    public void ARunWithNoBadOrMissFarFromEveryFloorCrossedNothing()
    {
        var crossable = StageBreakCauseSolver.CrossableGrades(500, 0, 98, 0, 0, 1000, MixEnum.Phoenix2);

        Assert.Empty(crossable);
    }

    [Fact]
    public void BreaksThatCouldHaveFallenAnywhereCanLeaveTwoLinesCrossable()
    {
        var crossable = StageBreakCauseSolver.CrossableGrades(900, 0, 0, 0, 6, 1000, MixEnum.Phoenix2);

        Assert.Equal(new[] { PhoenixLetterGrade.SSS, PhoenixLetterGrade.SSSPlus }, crossable);
    }

    [Fact]
    public void CrossableGradesReadEachMixsOwnFloors()
    {
        Assert.Equal(new[] { PhoenixLetterGrade.AA },
            StageBreakCauseSolver.CrossableGrades(500, 0, 100, 0, 0, 1000, MixEnum.Phoenix2));
        Assert.Empty(StageBreakCauseSolver.CrossableGrades(500, 0, 100, 0, 0, 1000, MixEnum.Phoenix));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void JudgementsThatOutnumberTheChartCrossNothing()
    {
        Assert.Empty(StageBreakCauseSolver.CrossableGrades(900, 0, 0, 0, 6, 800, MixEnum.Phoenix2));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-007")]
    public void EveryPlateOneJudgementBrokeIsListedStrictestFirst()
    {
        Assert.Equal(new[] { PhoenixPlate.PerfectGame, PhoenixPlate.UltimateGame, PhoenixPlate.ExtremeGame },
            StageBreakCauseSolver.BrokenPlates(0, 0, 1, 0));
    }

    [Fact]
    public void APlateIsBrokenOnlyByTheJudgementJustPastItsTolerance()
    {
        Assert.Equal(new[] { PhoenixPlate.MarvelousGame }, StageBreakCauseSolver.BrokenPlates(8, 0, 1, 6));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public void ReplaysOfOneChartShareTheGradeEveryRunCouldHaveCrossed()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 0, 0, 0, 6),
            new JudgementCounts(806, 1, 0, 0, 4)
        }, 1000, 26, MixEnum.Phoenix2);

        Assert.All(causes, cause => Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public void AStreakWithNoGradeInCommonLeavesEachRunItsOwnAnswer()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(251, 7, 0, 0, 2),
            new JudgementCounts(254, 8, 0, 0, 0)
        }, 597, 17, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSS, causes[0].PassGrade);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, causes[1].PassGrade);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public void TwoGradesInCommonTakeTheLineMostRunsGuess()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 0, 0, 0, 11),
            new JudgementCounts(950, 0, 0, 0, 11)
        }, 1000, 26, MixEnum.Phoenix2);

        Assert.All(causes, cause => Assert.Equal(PhoenixLetterGrade.SSPlus, cause.PassGrade));
    }

    [Fact]
    public void AStreakLeavesAWalkOffAlone()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 0, 0, 0, 6),
            new JudgementCounts(806, 1, 0, 0, 4),
            new JudgementCounts(500, 10, 5, 3, 51)
        }, 1000, 26, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSSPlus, causes[0].PassGrade);
        Assert.Equal(StageBreakCause.WalkedOff, causes[2]);
    }

    [Fact]
    public void ALoneRunSolvesExactlyAsItWouldOnItsOwn()
    {
        var alone = StageBreakCauseSolver.Solve(900, 0, 0, 0, 6, 1000, 26, MixEnum.Phoenix2);

        var streak = StageBreakCauseSolver.SolveStreak(new[] { new JudgementCounts(900, 0, 0, 0, 6) }, 1000, 26,
            MixEnum.Phoenix2);

        Assert.Equal(alone, Assert.Single(streak));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public void AStreakDropsThePlatesItsReplaysRuleOut()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(593, 14, 0, 0, 3),
            new JudgementCounts(697, 13, 2, 0, 2),
            new JudgementCounts(873, 21, 1, 0, 0),
            new JudgementCounts(104, 7, 2, 0, 5),
            new JudgementCounts(713, 16, 2, 0, 1),
            new JudgementCounts(701, 17, 3, 0, 0)
        }, 904, 21, MixEnum.Phoenix2);

        Assert.All(causes, cause =>
        {
            Assert.Equal(PhoenixLetterGrade.SSS, cause.PassGrade);
            Assert.Null(cause.PassPlate);
        });
    }

    [Fact]
    public void AStreakSwapsARunsHigherPlateForTheOneEveryReplayFits()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 5, 2, 0, 1),
            new JudgementCounts(900, 5, 2, 1, 1)
        }, 1000, 26, MixEnum.Phoenix2);

        Assert.All(causes, cause =>
        {
            Assert.Equal(PhoenixPlate.SuperbGame, cause.PassPlate);
            Assert.Equal(PhoenixLetterGrade.SSSPlus, cause.PassGrade);
        });
    }

    [Fact]
    [Trait("Verifies", "HISTORY-008")]
    public void ARunThatFitsNoTargetSitsOutTheStreak()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 0, 0, 0, 6),
            new JudgementCounts(806, 1, 0, 0, 4),
            new JudgementCounts(7, 0, 0, 0, 0)
        }, 1000, 26, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.SSSPlus, causes[0].PassGrade);
        Assert.Null(causes[0].PassPlate);
        Assert.Equal(PhoenixLetterGrade.SSSPlus, causes[1].PassGrade);
        Assert.True(causes[2].IsNonLifebarBreak);
        Assert.False(causes[2].IsNamed);
    }

    [Fact]
    public void ARunThatFitsNoTargetDoesNotBringBackAPlateTheReplaysRuledOut()
    {
        var causes = StageBreakCauseSolver.SolveStreak(new[]
        {
            new JudgementCounts(900, 5, 2, 0, 1),
            new JudgementCounts(900, 5, 2, 1, 1),
            new JudgementCounts(44, 24, 14, 3, 0)
        }, 1000, 21, MixEnum.Phoenix2);

        Assert.Equal(PhoenixPlate.SuperbGame, causes[0].PassPlate);
        Assert.Equal(PhoenixPlate.SuperbGame, causes[1].PassPlate);
        Assert.False(causes[2].IsNamed);
    }
}
