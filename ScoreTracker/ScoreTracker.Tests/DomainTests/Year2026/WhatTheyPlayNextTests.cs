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

public sealed class WhatTheyPlayNextTests
{
    private static readonly Chart[] Charts = AMadeUpYear.Charts(120, 18);

    private static RecapPlayBuilder Pass(int chart)
    {
        return new RecapPlayBuilder().On(Charts[chart]).Judged();
    }

    private static RecapPlayBuilder Lost(int chart)
    {
        return Pass(chart).CutShort();
    }

    private static RecapPlayer Whole(params IEnumerable<RecapPlayBuilder>[] sessions)
    {
        return new RecapPlayerBuilder().SeenWhole(InOrder(sessions));
    }

    private static RecapPlay[] InOrder(params IEnumerable<RecapPlayBuilder>[] sessions)
    {
        return sessions.SelectMany((session, day) =>
            session.InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(day))).ToArray();
    }

    private static IEnumerable<RecapPlayBuilder> Passes(int from, int count)
    {
        return Enumerable.Range(from, count).Select(Pass);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-015")]
    [InlineData(12, 4, true)]
    [InlineData(13, 4, false)]
    public void BestTwoOutOfThreeIsTheSameChartAgainAfterAThirdOfTheLostRuns(int lostRuns, int again, bool isEarned)
    {
        var chances = Enumerable.Range(0, lostRuns).SelectMany(i => new[] { Lost(i), Pass(i < again ? i : 40 + i) });

        Assert.Equal(new MeasuredBadge(again / (double)lostRuns, isEarned),
            Badge2026.BestTwoOutOfThree.Measured(Whole(chances, Passes(60, 30))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void ALostRunThatEndsTheSessionHasNoNextSongAndStopsAndWalkOffsAreNoLostRuns()
    {
        var ten = Enumerable.Range(0, 10).SelectMany(i => new[] { Lost(i), Pass(i) });
        var alsoNotLost = new[] { Pass(30).WalkedOff(), Pass(31), Pass(32).Stopped(), Pass(33), Lost(34) };

        Assert.Equal(new MeasuredBadge(1, true),
            Badge2026.BestTwoOutOfThree.Measured(Whole(ten.Concat(alsoNotLost), Passes(34, 30))));
        Assert.Null(Badge2026.BestTwoOutOfThree.Measured(Whole(ten.Skip(2).Concat(alsoNotLost), Passes(34, 30))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-015")]
    [InlineData(30, 3, true)]
    [InlineData(31, 3, false)]
    public void ThatOneDidntCountIsTheSameChartAgainAfterATenthOfThePasses(int passes, int again, bool isEarned)
    {
        var inARow = Enumerable.Range(0, passes).Select(i => Pass(i <= again ? 0 : i)).Append(Lost(100));
        var fails = Enumerable.Range(50, 30).Select(Lost);

        Assert.Equal(new MeasuredBadge(again / (double)passes, isEarned),
            Badge2026.ThatOneDidntCount.Measured(Whole(inARow, fails)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void BothNextSongBadgesNeedFiftyPlaysAndEnoughRunsWithANextSong()
    {
        var lost = Enumerable.Range(0, 24).Select(_ => Lost(0));

        Assert.NotNull(Badge2026.BestTwoOutOfThree.Measured(Whole(lost, Passes(60, 26))));
        Assert.Null(Badge2026.BestTwoOutOfThree.Measured(Whole(lost, Passes(60, 25))));
        Assert.Null(Badge2026.ThatOneDidntCount.Measured(Whole(lost, Passes(60, 30))));
        Assert.NotNull(Badge2026.ThatOneDidntCount.Measured(Whole(lost, Passes(60, 31))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-015")]
    [InlineData(20, true)]
    [InlineData(19, false)]
    public void TheUsualPleaseIsTwoFifthsOnChartsPassedInAnEarlierSession(int old, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(old / 50.0, isEarned),
            Badge2026.TheUsualPlease.Measured(Whole(Passes(0, 30), Passes(30 - old, 20))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void ThePassFromBeforeNeedsADateAndAnEarlierSessionOfAnyKind()
    {
        var usual = InOrder(Passes(0, 40), Passes(0, 10));
        var undated = Enumerable.Range(0, 10).Select(i => Pass(i).WithoutADate()
            .At(AMadeUpYear.AMondayEvening.AddDays(-9)).Build()).ToArray();
        var unseen = Passes(0, 40).InSessionsOf(40, AMadeUpYear.AMondayEvening.AddDays(-9));

        Assert.Equal(.2, Badge2026.TheUsualPlease.Measured(
            new RecapPlayerBuilder().SeenWhole(usual).Played(undated))!.Value.Value);
        Assert.Equal(new MeasuredBadge(1, true), Badge2026.TheUsualPlease.Measured(new RecapPlayerBuilder()
            .Played(unseen).Played(usual).Importing(usual[39].At.AddMinutes(9), usual[^1].At.AddMinutes(9))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-015")]
    [InlineData(45, true)]
    [InlineData(44, false)]
    public void NoSecondDatesIsNineTenthsFirstTries(int firstTries, bool isEarned)
    {
        var player = Whole(Passes(0, firstTries), Passes(0, 50 - firstTries));

        Assert.Equal(new MeasuredBadge(firstTries / 50.0, isEarned), Badge2026.NoSecondDates.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void AScoreWithoutADateFromBeforeIsAnEarlierTry()
    {
        var plays = InOrder(Passes(0, 25), Passes(25, 25));
        var typed = Enumerable.Range(0, 6).Select(i => Pass(i).WithoutADate()
            .At(AMadeUpYear.AMondayEvening.AddDays(i < 5 ? -9 : 9)).Build());

        Assert.Equal(new MeasuredBadge(.9, true),
            Badge2026.NoSecondDates.Measured(new RecapPlayerBuilder().SeenWhole(plays).Played(typed)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    [Trait("Verifies", "Y26BADGE-013")]
    public void OnlyWholeSessionsSayWhatCameNextAndFortyNineOfTheirPlaysAreNotEnough()
    {
        var fifty = new[] { Passes(0, 25), Passes(25, 25) };
        foreach (var badge in new[] { Badge2026.NoSecondDates, Badge2026.TheUsualPlease, Badge2026.ThatOneDidntCount })
        {
            Assert.NotNull(badge.Measured(Whole(fifty)));
            Assert.Null(badge.Measured(new RecapPlayerBuilder().Played(InOrder(fifty))));
        }

        Assert.Null(Badge2026.NoSecondDates.Measured(Whole(Passes(0, 25), Passes(25, 24))));
        Assert.Null(Badge2026.TheUsualPlease.Measured(Whole(Passes(0, 25), Passes(25, 24))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-015")]
    [InlineData(8, true)]
    [InlineData(7, false)]
    public void ThisIsntOverIsHalfOfTheChartsThatWonPlayedAgainInALaterSession(int again, bool isEarned)
    {
        var player = new RecapPlayerBuilder().Played(InOrder(Enumerable.Range(0, 15).Select(Lost),
            Enumerable.Range(0, again).Select(i => i % 2 == 0 ? Lost(i) : Pass(i)), Passes(20, 20), Passes(40, 20),
            Passes(60, 20)));

        Assert.Equal(new MeasuredBadge(again / 15.0, isEarned), Badge2026.ThisIsntOver.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void AChartWonWhenItWasFailedOrStoppedAndStillNotPassedAsTheSessionEnded()
    {
        var coOp = AMadeUpYear.Charts(1, 2, ChartType.CoOp)[0];
        var won = Enumerable.Range(0, 13).Select(Lost).Append(Pass(13).Stopped()).Append(Pass(14).WalkedOff());
        var didNotWin = new[]
        {
            Lost(15), Pass(15), Lost(110), new RecapPlayBuilder().On(coOp).CutShort()
        };
        var player = new RecapPlayerBuilder().Played(InOrder(Passes(110, 1), won.Concat(didNotWin),
            Passes(20, 20), Passes(40, 20), Passes(60, 20)));

        Assert.Equal(new MeasuredBadge(0, false), Badge2026.ThisIsntOver.Measured(player));
        Assert.Null(Badge2026.ThisIsntOver.Measured(new RecapPlayerBuilder().Played(InOrder(Passes(110, 1),
            won.Skip(1).Concat(didNotWin), Passes(20, 20), Passes(40, 20), Passes(60, 20)))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void ChartsThatFirstWonInTheLastThreeSessionsAreLeftOut()
    {
        RecapPlayer Losing(int lastChartIn)
        {
            var sessions = new[]
            {
                Enumerable.Range(0, 14).Select(Lost), Passes(20, 20), Passes(40, 20), Passes(60, 20), Passes(80, 20)
            };
            sessions[lastChartIn] = sessions[lastChartIn].Append(Lost(14));
            return new RecapPlayerBuilder().Played(InOrder(sessions));
        }

        Assert.NotNull(Badge2026.ThisIsntOver.Measured(Losing(1)));
        Assert.Null(Badge2026.ThisIsntOver.Measured(Losing(2)));
        Assert.Null(Badge2026.ThisIsntOver.Measured(Losing(4)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-015")]
    public void ThisIsntOverNeedsFiftyPlays()
    {
        RecapPlayer Playing(int others)
        {
            return new RecapPlayerBuilder().Played(InOrder(Enumerable.Range(0, 15).Select(Lost), Passes(20, others - 2),
                Passes(60, 1), Passes(61, 1)));
        }

        Assert.NotNull(Badge2026.ThisIsntOver.Measured(Playing(35)));
        Assert.Null(Badge2026.ThisIsntOver.Measured(Playing(34)));
    }
}
