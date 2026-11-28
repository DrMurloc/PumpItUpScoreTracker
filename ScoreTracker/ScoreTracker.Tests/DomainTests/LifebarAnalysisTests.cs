using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class LifebarAnalysisTests
{
    private const int HalfBar = LifebarAnalysis.VisibleLife / 2;
    private const int FullBar = LifebarAnalysis.VisibleLife - 1;

    [Theory]
    [InlineData(0, 18)]
    [InlineData(HalfBar, 38)]
    [InlineData(FullBar, 47)]
    [Trait("Verifies", "LIFECALC-012")]
    public void PerfectFilledMissesBreakEvenAtTheseCombos(int threshold, int expected)
    {
        var combo = LifebarAnalysis.BreakEvenCombo(DifficultyLevel.From(23), Judgment.Perfect, Judgment.Miss,
            threshold);

        Assert.Equal(expected, combo);
    }

    [Theory]
    [InlineData(0, 22)]
    [InlineData(HalfBar, 47)]
    [InlineData(FullBar, 56)]
    [Trait("Verifies", "LIFECALC-014")]
    public void GreatFilledMissesCostMoreComboThanPerfectFilledOnes(int threshold, int expected)
    {
        var combo = LifebarAnalysis.BreakEvenCombo(DifficultyLevel.From(23), Judgment.Great, Judgment.Miss, threshold);

        Assert.Equal(expected, combo);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-014")]
    public void BreakEvenCombosAreIdenticalAtEveryLevel()
    {
        foreach (var level in DifficultyLevel.All)
        {
            Assert.Equal(18, LifebarAnalysis.BreakEvenCombo(level, Judgment.Perfect, Judgment.Miss, 0));
            Assert.Equal(38, LifebarAnalysis.BreakEvenCombo(level, Judgment.Perfect, Judgment.Miss, HalfBar));
            Assert.Equal(22, LifebarAnalysis.BreakEvenCombo(level, Judgment.Great, Judgment.Miss, 0));

            if (level >= 10)
                Assert.Equal(47, LifebarAnalysis.BreakEvenCombo(level, Judgment.Perfect, Judgment.Miss, FullBar));
        }
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-014")]
    public void HoldingAFullBarIsImpossibleWhileTheOverflowIsThinnerThanOneMiss()
    {
        Assert.Null(LifebarAnalysis.BreakEvenCombo(DifficultyLevel.From(9), Judgment.Perfect, Judgment.Miss, FullBar));
        Assert.NotNull(LifebarAnalysis.BreakEvenCombo(DifficultyLevel.From(10), Judgment.Perfect, Judgment.Miss,
            FullBar));
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-014")]
    public void ClearingTheCliffOnBadsRecoversTheWholeBar()
    {
        var level = DifficultyLevel.From(23);

        Assert.Equal(18, LifebarAnalysis.BreakEvenCombo(level, Judgment.Perfect, Judgment.Bad, FullBar));
        Assert.True(LifebarAnalysis.SettlePoint(level, Judgment.Perfect, Judgment.Bad, 18)
                    > LifebarAnalysis.VisibleLife);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-012")]
    public void OneNoteBelowBreakEvenTheRunDies()
    {
        var level = DifficultyLevel.From(23);

        Assert.Equal(0, LifebarAnalysis.SettlePoint(level, Judgment.Perfect, Judgment.Miss, 17));
        Assert.True(LifebarAnalysis.SettlePoint(level, Judgment.Perfect, Judgment.Miss, 18) > 0);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-007")]
    public void OneMissEndsTheRunOnlyAtTwentySixLifeOrLessAtEveryLevel()
    {
        foreach (var level in DifficultyLevel.All)
        {
            Assert.Equal(1, LifebarAnalysis.MissesToFail(LifebarSimulator.At(level, 26, 0)));
            Assert.Equal(2, LifebarAnalysis.MissesToFail(LifebarSimulator.At(level, 27, 0)));
            Assert.Equal(3, LifebarAnalysis.MissesToFail(LifebarSimulator.At(level, 105, 0)));
            Assert.Equal(4, LifebarAnalysis.MissesToFail(LifebarSimulator.At(level, 120, 0)));
            Assert.Equal(0, LifebarAnalysis.MissesToFail(LifebarSimulator.At(level, 0, 0)));
        }
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-014")]
    public void SevenStraightMissesEndARunFromSongStartAtEveryLevel()
    {
        foreach (var level in DifficultyLevel.All)
        {
            Assert.Equal(7, LifebarAnalysis.ConsecutiveBreaksToFail(level, Judgment.Miss, false));
            Assert.Equal(10, LifebarAnalysis.ConsecutiveBreaksToFail(level, Judgment.Bad, false));
        }
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-014")]
    public void AFullBarBuysMoreMissesAndThatDoesScaleWithLevel()
    {
        Assert.Equal(15, LifebarAnalysis.ConsecutiveBreaksToFail(DifficultyLevel.From(23), Judgment.Miss, true));
        Assert.Equal(52, LifebarAnalysis.ConsecutiveBreaksToFail(DifficultyLevel.From(23), Judgment.Bad, true));

        var byLevel = DifficultyLevel.All
            .Select(l => LifebarAnalysis.ConsecutiveBreaksToFail(l, Judgment.Miss, true))
            .ToArray();

        Assert.Equal(byLevel.OrderBy(v => v), byLevel);
        Assert.True(byLevel.Last() > byLevel.First());
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-001")]
    public void OverflowIsThreeTimesLevelSquared()
    {
        foreach (var level in DifficultyLevel.All)
            Assert.Equal(3 * level * level, LifebarAnalysis.OverflowFor(level));
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-016")]
    public void NotesToThresholdReportsSurvivalAsNullAboveTheCliff()
    {
        var level = DifficultyLevel.From(23);

        Assert.Equal(14, LifebarAnalysis.NotesToThreshold(level, Judgment.Perfect, Judgment.Miss, 0, 0));
        Assert.Equal(414, LifebarAnalysis.NotesToThreshold(level, Judgment.Perfect, Judgment.Miss, 17, 0));
        Assert.Null(LifebarAnalysis.NotesToThreshold(level, Judgment.Perfect, Judgment.Miss, 18, 0));
    }

    [Fact]
    public void FillingTheBarTakesLongerOnGreatsThanPerfects()
    {
        var level = DifficultyLevel.From(23);

        Assert.Equal(249, LifebarAnalysis.NotesToFillBar(level, Judgment.Perfect));
        Assert.Equal(284, LifebarAnalysis.NotesToFillBar(level, Judgment.Great));
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-002")]
    [Trait("Verifies", "LIFECALC-008")]
    public void PreviewDeltaLeavesTheLiveSimulatorAlone()
    {
        var sim = new LifebarSimulator(DifficultyLevel.From(23), true);

        var delta = LifebarAnalysis.PreviewDelta(sim, Judgment.Miss, 1);

        Assert.Equal(-270, delta);
        Assert.Equal(sim.MaxLife, sim.CurrentLife);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-002")]
    public void AMissTaxesTheNextFiftyNotes()
    {
        var capped = new LifebarSimulator(DifficultyLevel.From(23));
        for (var i = 0; i < 60; i++) capped.ApplyJudgment(Judgment.Perfect);
        var wiped = capped.Fork();
        wiped.ApplyJudgment(Judgment.Miss);

        var cappedGain = LifebarAnalysis.PreviewDelta(capped, Judgment.Perfect, 50);
        var wipedGain = LifebarAnalysis.PreviewDelta(wiped, Judgment.Perfect, 50);

        Assert.Equal(450, cappedGain);
        Assert.Equal(303, wipedGain);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-005")]
    public void AtResumesExactlyWithNoDrift()
    {
        var sim = LifebarSimulator.At(DifficultyLevel.From(23), 1234, .42);

        Assert.Equal(1234, sim.CurrentLife);
        Assert.Equal(.42, sim.LifeMultiplier);

        var carried = sim;
        foreach (var level in new[] { 24, 25, 26, 25, 24, 23 })
            carried = LifebarSimulator.At(DifficultyLevel.From(level), carried.CurrentLife, carried.LifeMultiplier);

        Assert.Equal(1234, carried.CurrentLife);
        Assert.Equal(.42, carried.LifeMultiplier);
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-005")]
    public void AtClampsToTheNewLevelsCeiling()
    {
        var dropped = LifebarSimulator.At(DifficultyLevel.From(1), 2587, LifebarSimulator.MaxLifeMultiplier);

        Assert.Equal(1003, dropped.CurrentLife);
        Assert.Equal(LifebarSimulator.MaxLifeMultiplier, dropped.LifeMultiplier);
        Assert.Equal(0, LifebarSimulator.At(DifficultyLevel.From(20), -5, 5).CurrentLife);
        Assert.Equal(LifebarSimulator.MaxLifeMultiplier,
            LifebarSimulator.At(DifficultyLevel.From(20), 100, 5).LifeMultiplier);
    }

    [Fact]
    public void ForkCopiesTheHiddenMultiplierNotJustTheLife()
    {
        var sim = new LifebarSimulator(DifficultyLevel.From(23));
        for (var i = 0; i < 40; i++) sim.ApplyJudgment(Judgment.Perfect);

        var fork = sim.Fork();

        Assert.Equal(sim.CurrentLife, fork.CurrentLife);
        Assert.Equal(sim.LifeMultiplier, fork.LifeMultiplier);
        fork.ApplyJudgment(Judgment.Perfect);
        Assert.NotEqual(sim.CurrentLife, fork.CurrentLife);
    }
}
