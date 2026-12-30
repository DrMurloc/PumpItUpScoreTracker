using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartGoalsTests
{
    private static RecordedPhoenixScore Best(int score, JudgementCounts? judgements = null, bool isBroken = false)
    {
        return new RecordedPhoenixScore(Guid.NewGuid(), score, null, isBroken, DateTimeOffset.UnixEpoch, Judgements: judgements);
    }

    private static ChartGoals? Goals(int? notes, RecordedPhoenixScore? best, ScoreWorths? worths = null,
        ScoresAmongPeers? peers = null, MixEnum mix = MixEnum.Phoenix2)
    {
        return ChartGoals.For(mix, notes, best, worths ?? ScoreWorths.None, peers ?? ScoresAmongPeers.None);
    }

    private static ScoresAmongPeers Ahead(int score)
    {
        return ScoresAmongPeers.None with { JustAhead = new PlayerAhead(Guid.NewGuid(), "PlayerTwo", null, score, true, false) };
    }

    private static string[] Names(ChartGoals goals)
    {
        return goals.All.Select(goal => goal.Player?.Name ?? goal.Grade?.GetName() ?? "a Perfect Game").ToArray();
    }

    [Fact]
    public void FourGreatsFromTheNextGradeOrTheTwoMissesThereWere()
    {
        var goals = Goals(904, Best(988_643, new JudgementCounts(880, 20, 2, 0, 2)))!;

        Assert.Equal(GoalWay.Up, goals.Way);
        Assert.Equal(["SSS", "SSS+", "a Perfect Game"], Names(goals));
        Assert.Same(goals.All[0], goals.Picked);
        Assert.Equal((1_357, 4, new OtherWayThere(Judgment.Miss, 2, 2)), (goals.Picked.Points, goals.Picked.Greats, goals.Picked.Or));
    }

    [Fact]
    public void ThirteenGreatsFromAPerfectGame()
    {
        var goals = Goals(955, Best(994_582, new JudgementCounts(942, 13, 0, 0, 0)))!;

        Assert.Equal(["SSS+", "a Perfect Game"], Names(goals));
        Assert.True(goals.All[1].IsPerfectGame);
        Assert.Equal([2, 13], goals.All.Select(goal => goal.Greats!.Value));
        Assert.All(goals.All, goal => Assert.Null(goal.Or));
    }

    [Fact]
    public void WithoutANumberOfNotesThePointsStandAlone()
    {
        var goals = Goals(null, Best(949_820, new JudgementCounts(900, 50, 5, 0, 9)))!;

        Assert.Equal(["AAA", "AAA+", "S"], Names(goals));
        Assert.Equal((180, null, null), (goals.Picked.Points, goals.Picked.Greats, goals.Picked.Or));
    }

    [Theory]
    [InlineData(5, 3, 3, 5)]
    [InlineData(0, 4, 4, 4)]
    [InlineData(2, 9, 4, 9)]
    public void TheOtherWayIsTheFirstKindThatMakesUpThePointsByItself(int misses, int goods, int needed, int had)
    {
        var or = Goals(1_000, Best(982_000, new JudgementCounts(900, 40, goods, 0, misses)))!.Picked.Or;

        Assert.Equal(new OtherWayThere(misses == 5 ? Judgment.Miss : Judgment.Good, needed, had), or);
    }

    [Fact]
    public void SomebodyJustAheadStandsAmongTheGradesAndTheGradeStaysPicked()
    {
        var goals = Goals(1_173, Best(984_156), peers: Ahead(984_403))!;

        Assert.Equal(["PlayerTwo", "SS+", "SSS", "SSS+"], Names(goals));
        Assert.Equal((984_404, 1), ((int)goals.All[0].Score, goals.All[0].Greats));
        Assert.Equal(PhoenixLetterGrade.SSPlus, goals.Picked.Grade);
        Assert.Equal(3, goals.Picked.Greats);
    }

    [Theory]
    [InlineData(994_999, 4)]
    [InlineData(995_000, 3)]
    [InlineData(998_000, 3)]
    public void SomebodyPastTheLastGoalIsNoGoal(int ahead, int goals)
    {
        Assert.Equal(goals, Goals(1_173, Best(984_156), peers: Ahead(ahead))!.All.Count);
    }

    [Fact]
    public void AGoalSaysWhatItWouldBring()
    {
        var standing = new PeerStanding(30, 26, 8, 0, 0, Array.Empty<PeerStandingSource>(), null);
        var goal = Goals(1_173, Best(984_156),
            new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [985_000] = new(349.21, 2.35, 1) }, null),
            ScoresAmongPeers.None with { Standings = new Dictionary<PhoenixScore, PeerStanding> { [985_000] = standing } })!.Picked;

        Assert.Equal((2.35, standing), (goal.Gain, goal.Standing));
    }

    [Fact]
    public void APerfectGameLeavesNothingToAimFor()
    {
        Assert.Null(Goals(984, Best(1_000_000)));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    public void AMixScoredInLettersHasNoGoals(MixEnum mix)
    {
        Assert.Null(Goals(984, null, mix: mix));
        Assert.Empty(ChartGoals.ScoresToAskFor(mix));
    }

    [Fact]
    public void HalfOfThePeersSayWhichGradeToAimFor()
    {
        var goals = Goals(1_000, Best(940_000, isBroken: true),
            peers: ScoresAmongPeers.None with { HalfHave = new MiddleScore(952_300, 23) })!;

        Assert.Equal(GoalWay.Room, goals.Way);
        Assert.Equal(["AA+", "AAA", "AAA+", "S"], Names(goals));
        Assert.Equal(PhoenixLetterGrade.AAA, goals.Picked.Grade);
        Assert.Equal(new MiddleScore(952_300, 23), goals.HalfHave);
        Assert.Equal([150, 125, 100, 75], goals.All.Select(goal => goal.Greats!.Value));
    }

    [Theory]
    [InlineData(4, 11, "S")]
    [InlineData(3, 3, "S")]
    [InlineData(0, 2, null)]
    public void WhereHardlyAnybodyPassedItsTheGradeThePlayerUsuallyGets(int peers, int passes, string? usual)
    {
        var goals = Goals(1_000, null,
            new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth>(), new MiddleScore(971_000, passes)),
            ScoresAmongPeers.None with { HalfHave = peers == 0 ? null : new MiddleScore(990_000, peers) })!;

        Assert.Equal(usual, goals.Usual?.GetName());
        Assert.Null(goals.HalfHave);
        Assert.Equal(["AAA+", "S", "S+", "SS"], Names(goals));
        Assert.Equal(PhoenixLetterGrade.S, goals.Picked.Grade);
    }

    [Theory]
    [InlineData(997_000, MixEnum.Phoenix2, "SSS SSS+", "SSS+")]
    [InlineData(100_000, MixEnum.Phoenix2, "D C B", "D")]
    [InlineData(992_000, MixEnum.Rise, "SS SSS", "SSS")]
    [InlineData(960_000, MixEnum.Rise, "AA S SS SSS", "S")]
    public void AtTheEndsOfTheLadderThereAreFewerGoalsAndNeverAnF(int half, MixEnum mix, string offered, string picked)
    {
        var goals = Goals(1_000, null, peers: ScoresAmongPeers.None with { HalfHave = new MiddleScore(half, 9) }, mix: mix)!;

        Assert.Equal(offered.Split(' '), Names(goals));
        Assert.Equal(picked, goals.Picked.Grade!.Value.GetName());
    }

    [Fact]
    public void EveryScoreAGoalCanHaveIsAskedFor()
    {
        var asked = ChartGoals.ScoresToAskFor(MixEnum.Phoenix2);

        foreach (var best in new[] { null, Best(300_000), Best(870_000), Best(984_156), Best(999_000) })
            Assert.All(Goals(1_000, best)!.All, goal => Assert.Contains(goal.Score, asked));
    }
}
