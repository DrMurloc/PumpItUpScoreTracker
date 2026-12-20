using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BestAttemptPolicyTests
{
    public static TheoryData<string, int?, PhoenixPlate?, bool, int?, PhoenixPlate?, bool, bool>
        Comparisons => new()
    {
        { "higher score wins", 900000, PhoenixPlate.FairGame, false, 950000, PhoenixPlate.FairGame, false, true },
        { "lower score loses", 950000, PhoenixPlate.FairGame, false, 900000, PhoenixPlate.FairGame, false, false },
        { "identical is no change", 950000, PhoenixPlate.FairGame, false, 950000, PhoenixPlate.FairGame, false, false },
        { "better plate at a lower score loses", 950000, PhoenixPlate.FairGame, false, 900000,
            PhoenixPlate.SuperbGame, false, false },
        { "better plate at the same score wins", 950000, PhoenixPlate.FairGame, false, 950000,
            PhoenixPlate.SuperbGame, false, true },
        { "worse plate at the same score loses", 950000, PhoenixPlate.SuperbGame, false, 950000,
            PhoenixPlate.FairGame, false, false },
        { "worse plate at a higher score still wins", 900000, PhoenixPlate.PerfectGame, false, 950000,
            PhoenixPlate.RoughGame, false, true },
        { "a pass beats a higher break", 999999, null, true, 100000, PhoenixPlate.RoughGame, false, true },
        { "a break never beats a pass", 100000, PhoenixPlate.RoughGame, false, 999999, null, true, false },
        { "a better break beats a worse break", 100000, null, true, 200000, null, true, true },
        { "a worse break loses to a better break", 200000, null, true, 100000, null, true, false },
        { "any score beats no score", null, null, false, 1, PhoenixPlate.RoughGame, false, true },
        { "no score does not beat a score", 1, PhoenixPlate.RoughGame, false, null, null, false, false },
        { "no score does not beat no score", null, null, false, null, null, false, false }
    };

    [Theory]
    [MemberData(nameof(Comparisons))]
    [Trait("Verifies", "BEST-002")]
    public void BeatsFollowsPassThenScoreThenPlate(string because, int? storedScore,
        PhoenixPlate? storedPlate, bool storedIsBroken, int? incomingScore, PhoenixPlate? incomingPlate,
        bool incomingIsBroken, bool expected)
    {
        var actual = BestAttemptPolicy.Beats(Score(storedScore), storedPlate, storedIsBroken,
            Score(incomingScore), incomingPlate, incomingIsBroken);

        Assert.True(actual == expected, $"{because} — expected {expected}, got {actual}");
    }

    private static PhoenixScore? Score(int? score)
    {
        return score == null ? null : PhoenixScore.From(score.Value);
    }

    [Fact]
    [Trait("Verifies", "BEST-002")]
    public void AnythingBeatsNoRecordAtAll()
    {
        Assert.True(BestAttemptPolicy.Beats(null, 0, null, true));
        Assert.True(BestAttemptPolicy.Beats(null, null, null, false));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [Trait("Verifies", "BEST-005")]
    public void PlateSurvivesOnlyOnAPass(bool isBroken, bool expectPlate)
    {
        Assert.Equal(expectPlate ? PhoenixPlate.SuperbGame : null,
            BestAttemptPolicy.PlateFor(isBroken, PhoenixPlate.SuperbGame));
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    public void AWalkOffIsABreakWithNothingHit()
    {
        Assert.True(BestAttemptPolicy.IsWalkOff(true, 0, new JudgementCounts(0, 0, 0, 0, 51)));
        Assert.True(BestAttemptPolicy.IsWalkOff(true, 0, new JudgementCounts(0, 0, 0, 0, 0)));
        Assert.False(BestAttemptPolicy.IsWalkOff(true, null, new JudgementCounts(134, 2, 0, 0, 70)));
        Assert.False(BestAttemptPolicy.IsWalkOff(true, null, new JudgementCounts(0, 0, 1, 0, 51)));
    }

    [Fact]
    [Trait("Verifies", "BEST-007")]
    public void AStageBreakCanNeverBeARecordAndAFinishedFailCan()
    {
        Assert.False(BestAttemptPolicy.CanBeRecord(true));
        Assert.True(BestAttemptPolicy.CanBeRecord(false));
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    [Trait("Verifies", "RECORD-005")]
    public void AZeroScoringBreakWithNoBreakdownIsAWalkOff()
    {
        Assert.True(BestAttemptPolicy.IsWalkOff(true, 0, null));
        Assert.False(BestAttemptPolicy.IsWalkOff(true, 250000, null));
    }

    [Fact]
    [Trait("Verifies", "BEST-006")]
    public void APassIsNeverAWalkOffEvenAtZero()
    {
        Assert.False(BestAttemptPolicy.IsWalkOff(false, 0, new JudgementCounts(0, 0, 0, 0, 0)));
    }
}
