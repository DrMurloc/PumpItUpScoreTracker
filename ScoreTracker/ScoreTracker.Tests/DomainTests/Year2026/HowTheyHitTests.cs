using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class HowTheyHitTests
{
    private static readonly DateTimeOffset August20 = new(2026, 8, 20, 0, 0, 0, TimeSpan.Zero);

    private readonly Chart[] _charts = AMadeUpYear.Charts(10, 20);

    private static RecapPlayer FirstPasses(IReadOnlyList<Chart> charts, int greats = 600, int goods = 200,
        int bads = 100, int misses = 100, int score = 950_000, double level = 20)
    {
        return new RecapPlayerBuilder().AtLevel(level).Played(charts.Select((chart, i) =>
        {
            int Part(int all) => all / charts.Count + (i < all % charts.Count ? 1 : 0);
            var perfects = chart.NoteCount!.Value - Part(greats) - Part(goods) - Part(bads) - Part(misses);
            return new RecapPlayBuilder().On(chart).Scoring(score)
                .Judged(perfects, Part(greats), Part(goods), Part(bads), Part(misses));
        }).InSessionsOf(10));
    }

    private static RecapPlayer LostRuns(IEnumerable<Chart> charts, int goods, int misses = 19)
    {
        return new RecapPlayerBuilder().Played(charts
            .Select(chart => new RecapPlayBuilder().On(chart).Judged(500, 50, goods, 0, misses).CutShort())
            .InSessionsOf(10));
    }

    private static RecapPlayer SinceAugust(int passes, int lost = 0, int stopped = 0, int walkedOff = 0,
        DateTimeOffset? from = null)
    {
        var charts = AMadeUpYear.Charts(passes + lost + stopped + walkedOff, 15);
        return new RecapPlayerBuilder().Played(charts.Select((chart, i) =>
        {
            var play = new RecapPlayBuilder().On(chart).Judged();
            return i < passes ? play
                : i < passes + lost ? play.Failed()
                : i < passes + lost + stopped ? play.Stopped()
                : play.WalkedOff();
        }).InSessionsOf(20, from ?? August20));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-005")]
    [InlineData(151, 100, 152 / 101.0, true)]
    [InlineData(150, 100, 151 / 101.0, false)]
    [InlineData(79, 39, 2, false)]
    public void APumpMashterHasHalfAgainAsManyBadsForEveryMissAndNoFewerBadsThanOthers(int bads, int misses,
        double times, bool isEarned)
    {
        var measured = Badge2026.PumpMashter.Measured(FirstPasses(_charts, bads: bads, misses: misses),
            FirstPasses(_charts))!.Value;

        Assert.Equal(times, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-005")]
    public void OtherPeoplesNumbersAreAddedUpOverThePasses()
    {
        var charts = AMadeUpYear.Charts(14, 20);

        var measured = Badge2026.PumpMashter.Measured(FirstPasses(charts, bads: 209, misses: 111),
            FirstPasses(charts, bads: 139, misses: 139));

        Assert.Equal(1.5 / .8, measured!.Value.Value, 9);
        Assert.True(measured.Value.IsEarned);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-005")]
    [InlineData(171, .071, true)]
    [InlineData(169, .069, false)]
    public void LeftItOnReadIsSevenPointsMoreMissesAmongTheSlips(int misses, double more, bool isEarned)
    {
        var measured = Badge2026.LeftItOnRead.Measured(FirstPasses(_charts, greats: 700 - misses, misses: misses),
            FirstPasses(_charts))!.Value;

        Assert.Equal(more, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-005")]
    [InlineData(681, .081, true)]
    [InlineData(679, .079, false)]
    public void ItsCalledGreatForAReasonIsEightPointsMoreGreatsAmongTheSlips(int greats, double more, bool isEarned)
    {
        var measured = Badge2026.ItsCalledGreatForAReason.Measured(
            FirstPasses(_charts, greats: greats, goods: 800 - greats), FirstPasses(_charts))!.Value;

        Assert.Equal(more, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-005")]
    public void NineHardFirstPassesAreNotEnoughAndPassesWithoutASlipSayNothingAboutSlips()
    {
        var nine = AMadeUpYear.Charts(9, 20);

        Assert.Null(Badge2026.PumpMashter.Measured(FirstPasses(nine), FirstPasses(nine)));
        Assert.Null(Badge2026.LeftItOnRead.Measured(FirstPasses(_charts, 0, 0, 0, 0), FirstPasses(_charts)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-003")]
    [InlineData(2, 3, 5)]
    [InlineData(3, 2, 5)]
    [InlineData(4, 1, 4)]
    public void HardFirstPassesAreWholeLevelsFromTheTopUntilAThirdIsIn(int s20s, int s19s, int picked)
    {
        var charts = AMadeUpYear.Charts(7, 18).Concat(AMadeUpYear.Charts(s19s, 19)).Concat(AMadeUpYear.Charts(s20s, 20))
            .Concat(AMadeUpYear.Charts(8, 24, ChartType.Double)).ToArray();

        var hard = JudgedRuns.HardFirstPassesOf(FirstPasses(charts).Scores.Mixes[MixEnum.Phoenix2]);

        Assert.Equal(charts.Where(chart => chart.Type == ChartType.Single).OrderByDescending(chart => (int)chart.Level)
            .Take(picked).Select(chart => chart.Id).ToHashSet(), hard.Select(pass => pass.Chart.Id).ToHashSet());
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-003")]
    [InlineData(10, 10)]
    [InlineData(9, 0)]
    public void ALevelTenCanBeAHardFirstPassAndALevelNineCannot(int level, int picked)
    {
        var player = FirstPasses(AMadeUpYear.Charts(10, level));

        Assert.Equal(picked, JudgedRuns.HardFirstPassesOf(player.Scores.Mixes[MixEnum.Phoenix2]).Count);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-003")]
    public void OnlyTheFirstPassOfAChartCountsAndOnlyWithAJudgmentForEveryNoteFromLevelTenUp()
    {
        var easy = AMadeUpYear.Charts(10, 9);
        var player = new RecapPlayerBuilder()
            .Played(_charts.Concat(easy).Select(chart => new RecapPlayBuilder().On(chart).Judged()).InSessionsOf(20))
            .Played(_charts.Select(chart => new RecapPlayBuilder().On(chart).Judged(1000, 0, 0, 0, 0))
                .InSessionsOf(20, AMadeUpYear.AMondayEvening.AddDays(7)))
            .Played(_charts.Take(1).Select(chart => new RecapPlayBuilder().On(chart).WithoutADate())
                .InSessionsOf(1, AMadeUpYear.AMondayEvening.AddDays(-7)))
            .Build();

        var hard = JudgedRuns.HardFirstPassesOf(player.Scores.Mixes[MixEnum.Phoenix2]);

        Assert.Equal(_charts.Skip(1).Select(chart => chart.Id).ToHashSet(),
            hard.Select(pass => pass.Chart.Id).ToHashSet());
        Assert.All(hard, pass => Assert.Equal(900, pass.Judgements!.Perfects));
        Assert.Empty(JudgedRuns.HardFirstPassesOf(new RecapPlayerBuilder()
            .Played(_charts.Select(chart => new RecapPlayBuilder().On(chart).Judged(899)).InSessionsOf(10)).Build()
            .Scores.Mixes[MixEnum.Phoenix2]));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-003")]
    public void AChartPassedBeforeOnPhoenixIsStillAFirstPassOnPhoenix2()
    {
        var player = FirstPasses(_charts, bads: 151);
        var before = _charts.Aggregate(new RecapPlayerBuilder().WithId(player.Id)
                .Played(player.Scores.Mixes[MixEnum.Phoenix2].Plays),
            (builder, chart) => builder.Passed(chart, 990_000, MixEnum.Phoenix));

        Assert.True(Badge2026.PumpMashter.IsHeldBy(before, FirstPasses(_charts)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-004")]
    public void TheLevelsAverageCountsAsFourMoreRunsAndYourOwnAreLeftOut()
    {
        var me = Guid.NewGuid();
        var charts = AMadeUpYear.Charts(2, 24, ChartType.Double);
        JudgedRun Pass(Chart chart, int score) => JudgedRun.Of(new RecapPlayBuilder().On(chart).Scoring(score).Judged());
        var others = new OtherPeoplesRuns(new Dictionary<Guid, JudgedRun[]>
        {
            [Guid.NewGuid()] = [Pass(charts[0], 912_000), Pass(charts[1], 954_000)], [Guid.NewGuid()] = [Pass(charts[1], 954_000)],
            [me] = [Pass(charts[0], 990_000), Pass(charts[1], 700_000)]
        }, run => [run.Score!.Value]);

        Assert.Equal(934_400, Assert.Single(others.AverageLeavingOut(me)(Pass(charts[0], 990_000))!), 6);
        Assert.Null(others.AverageLeavingOut(me)(Pass(AMadeUpYear.Charts(1, 27, ChartType.Double)[0], 990_000)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-004")]
    public void ARunNobodyElseHasAnythingLikeIsLeftOutAndNotComparedWithZero()
    {
        var alone = AMadeUpYear.Charts(1, 20).Append(AMadeUpYear.Charts(1, 26)[0]).ToArray();
        RecapPlayer With(IReadOnlyList<Chart> charts) => FirstPasses(charts, bads: 151 * charts.Count / 10);

        var everythingCompared = Badge2026.PumpMashter.Measured(With(_charts), FirstPasses(_charts))!.Value;
        var withOneAlone = Badge2026.PumpMashter.Measured(new RecapPlayerBuilder().Played(
                With(_charts).Scores.Mixes[MixEnum.Phoenix2].Plays.Append(new RecapPlayBuilder().On(alone[1])
                    .At(AMadeUpYear.AMondayEvening.AddDays(3)).Judged(700, 0, 0, 150, 150))),
            FirstPasses(_charts))!.Value;

        Assert.Equal(everythingCompared, withOneAlone);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-004")]
    [Trait("Verifies", "DECK-010")]
    public void ASecondAccountIsComparedWithNobodysAndNotWithTheAccountItBelongsTo()
    {
        var first = FirstPasses(_charts, misses: 400);
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id)
            .Played(FirstPasses(_charts, bads: 151).Scores.Mixes[MixEnum.Phoenix2].Plays).Build();
        var others = FirstPasses(_charts);

        Assert.Equal(152 / 101.0, Badge2026.PumpMashter.Measured(second, first, others)!.Value.Value, 9);
        Assert.Equal(Badge2026.PumpMashter.Measured(first, others), Badge2026.PumpMashter.Measured(first, second, others));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-006")]
    [InlineData(54, true, false)]
    [InlineData(53, false, false)]
    [InlineData(7, false, false)]
    [InlineData(6, false, true)]
    public void ScoresOnHardFirstPassesAreRankedAmongTheSixtyNearestInLevel(int below, bool isHigh, bool isLow)
    {
        var nearby = Enumerable.Range(1, 60).Select(i => FirstPasses(_charts, score: 900_000 + 1_000 * i));
        var farAway = Enumerable.Range(1, 20).Select(i => FirstPasses(_charts, score: 800_000 + i, level: 26));
        var player = FirstPasses(_charts, score: 900_500 + 1_000 * below);
        var others = nearby.Concat(farAway).ToArray();

        Assert.Equal(new MeasuredBadge(below, isHigh), Badge2026.SightreadOrSecretPractice.Measured(player, others));
        Assert.Equal(new MeasuredBadge(below, isLow), Badge2026.RoughGameGoodTime.Measured(player, others));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-007")]
    [InlineData(40, 41 / 20.0, true)]
    [InlineData(38, 39 / 20.0, false)]
    public void GoingDownSwingingIsTwiceOtherPeoplesGoodsAndBadsForEveryMiss(int goods, double times, bool isEarned)
    {
        var measured = Badge2026.GoesDownSwinging.Measured(LostRuns(_charts, goods), LostRuns(_charts, 19))!.Value;

        Assert.Equal(times, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-007")]
    public void FourTimesAndAQuarterComeToOnce()
    {
        var player = new RecapPlayerBuilder()
            .Played(LostRuns(_charts.Take(5), 79).Scores.Mixes[MixEnum.Phoenix2].Plays)
            .Played(LostRuns(_charts.Skip(5), 4).Scores.Mixes[MixEnum.Phoenix2].Plays);

        Assert.Equal(1, Badge2026.GoesDownSwinging.Measured(player, LostRuns(_charts, 19))!.Value.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-007")]
    public void ALostRunIsComparedWithTheOnesThatEndedTheSameWay()
    {
        var finished = new RecapPlayerBuilder().Played(_charts
            .Select(chart => new RecapPlayBuilder().On(chart).Judged(500, 50, 400, 0, 50).Failed()).InSessionsOf(10));

        Assert.Equal(41 / 20.0, Badge2026.GoesDownSwinging.Measured(LostRuns(_charts, 40), LostRuns(_charts, 19),
            finished)!.Value.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-007")]
    public void OnlyLostSinglesAndDoublesFromLevelTenUpWithAHundredNotesAreFights()
    {
        var charts = AMadeUpYear.Charts(1, 9).Concat(AMadeUpYear.Charts(1, 2, ChartType.CoOp)).ToArray();
        var player = LostRuns(_charts.Take(9), 40).Scores.Mixes[MixEnum.Phoenix2].Plays
            .Append(new RecapPlayBuilder().On(_charts[9]).Judged(500, 50, 40, 0, 19).Stopped())
            .Append(new RecapPlayBuilder().On(_charts[9]).Judged(500, 50, 40, 0, 60).WalkedOff())
            .Append(new RecapPlayBuilder().On(_charts[9]).Judged(40, 0, 40, 0, 19).CutShort())
            .Append(new RecapPlayBuilder().On(charts[0]).Judged(500, 50, 40, 0, 19).CutShort())
            .Append(new RecapPlayBuilder().On(charts[1]).Judged(500, 50, 40, 0, 19).CutShort()).ToArray();

        Assert.Null(Badge2026.GoesDownSwinging.Measured(new RecapPlayerBuilder().Played(player),
            LostRuns(_charts, 19)));
        Assert.NotNull(Badge2026.GoesDownSwinging.Measured(new RecapPlayerBuilder().Played(player
                .Append(new RecapPlayBuilder().On(AMadeUpYear.Charts(1, 10)[0]).Judged(41, 0, 40, 0, 19).CutShort())),
            LostRuns(_charts, 19)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-002")]
    public void AStopIsNoFailAWalkOffIsAFailButNoLostRunAndACoOpIsAlwaysALostRun()
    {
        var single = _charts[0];
        var coOp = AMadeUpYear.Charts(1, 3, ChartType.CoOp)[0];
        (bool, bool, bool) Endings(RecapPlay play) => (play.IsAStop, play.IsAFail, play.IsALostRun);

        Assert.Equal((false, false, false), Endings(new RecapPlayBuilder().On(single)));
        Assert.Equal((true, false, false), Endings(new RecapPlayBuilder().On(single).Judged(412, 1, 0, 0, 0).Stopped()));
        Assert.Equal((false, true, false), Endings(new RecapPlayBuilder().On(single).WalkedOff()));
        Assert.Equal((false, true, true), Endings(new RecapPlayBuilder().On(single).CutShort()));
        Assert.Equal((false, true, true), Endings(new RecapPlayBuilder().On(single).Failed()));
        Assert.Equal((false, true, true), Endings(new RecapPlayBuilder().On(coOp).CutShort()));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-008")]
    [InlineData(15, 15, true)]
    [InlineData(16, 14, false)]
    public void EyesBiggerThanYourFeetIsHalfOfAllPlaysFailedWithStopsLeftOut(int passes, int fails, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(fails / 30.0, isEarned),
            Badge2026.EyesBiggerThanYourFeet.Measured(SinceAugust(passes, fails - 2, 10, 2)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-008")]
    [InlineData(95, 5, true)]
    [InlineData(96, 5, false)]
    [InlineData(76, 4, false)]
    public void IfAtFirstYouDontSssIsFivePercentStoppedAndFiveRuns(int others, int stops, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(stops / (double)(others + stops), isEarned),
            Badge2026.IfAtFirstYouDontSss.Measured(SinceAugust(others, stopped: stops)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-008")]
    [InlineData(9, 3, true)]
    [InlineData(10, 3, false)]
    public void ExitStageBreakIsAQuarterOfTheFailsWalkedOff(int lost, int walkedOff, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(walkedOff / (double)(lost + walkedOff), isEarned),
            Badge2026.ExitStageBreak.Measured(SinceAugust(1, lost, 20, walkedOff)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-008")]
    public void FortyPlaysOrTenFailsAreNeededAndOnlyFromAugust20On()
    {
        var before = SinceAugust(20, 20, 20, 20, August20.AddDays(-30));

        Assert.Null(Badge2026.EyesBiggerThanYourFeet.Measured(SinceAugust(9, 20, 10)));
        Assert.Null(Badge2026.IfAtFirstYouDontSss.Measured(SinceAugust(29, 0, 10)));
        Assert.Null(Badge2026.ExitStageBreak.Measured(SinceAugust(40, 5, 0, 4)));
        Assert.Null(Badge2026.EyesBiggerThanYourFeet.Measured(before));
        Assert.Null(Badge2026.ExitStageBreak.Measured(before));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-008")]
    public void TheSamePlayKeptTwiceCountsOnceAndTwoStopsOnTheSameNoteAreTwo()
    {
        var charts = AMadeUpYear.Charts(39, 15);
        RecapPlay[] Kept(Func<RecapPlayBuilder, RecapPlayBuilder> last)
        {
            return charts.Append(charts[0]).Select((chart, i) =>
            {
                var play = new RecapPlayBuilder().On(chart).Judged(412, 1, 0, 0, 0);
                return i is 0 or 39 ? last(play) : play;
            }).InSessionsOf(40, August20);
        }

        Assert.Null(Badge2026.IfAtFirstYouDontSss.Measured(new RecapPlayerBuilder().Played(Kept(play => play))));
        Assert.Equal(2 / 40.0, Badge2026.IfAtFirstYouDontSss.Measured(new RecapPlayerBuilder()
            .Played(Kept(play => play.Stopped())))!.Value.Value);
    }
}
