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

public sealed class InTheSameSecondTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;

    private readonly Chart _airplaneD18 = new ChartBuilder().WithSongName("Airplane").WithType(ChartType.Double)
        .WithLevel(18).Build();
    private readonly Chart _airplaneS17 = new ChartBuilder().WithSongName("Airplane").WithLevel(17).Build();

    private static RecapPlayer Playing(params RecapPlayBuilder[] plays)
    {
        return new RecapPlayerBuilder().Played(plays.Select(play => play.Build()));
    }

    private static RecapPlayBuilder A(Chart chart, int score, double secondsLater = 0)
    {
        return new RecapPlayBuilder().On(chart).Scoring(score).At(Evening.AddSeconds(secondsLater));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-010")]
    [InlineData(987_120, 1, true)]
    [InlineData(987_120, -1, true)]
    [InlineData(987_120, 2, false)]
    [InlineData(987_121, 0, false)]
    public void TwinsiesIsTheSameScoreOnTheSameChartAtMostASecondApart(int otherScore, int secondsLater, bool isHeld)
    {
        var done = Achievement2026.Twinsies.DoneBy(Playing(A(_airplaneS17, 987_120)),
            Playing(A(_airplaneS17, otherScore, secondsLater)));

        Assert.Equal(isHeld ? new Achieved(_airplaneS17.Id, null, null, 987_120) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-010")]
    public void TwoChartsOfOneSongAMillionEachAndAPlayWithoutADateAreNotTwinsies()
    {
        Assert.Null(Achievement2026.Twinsies.DoneBy(Playing(A(_airplaneS17, 987_120)), Playing(A(_airplaneD18, 987_120))));
        Assert.Null(Achievement2026.Twinsies.DoneBy(Playing(A(_airplaneS17, 1_000_000)),
            Playing(A(_airplaneS17, 1_000_000))));
        Assert.Null(Achievement2026.Twinsies.DoneBy(Playing(A(_airplaneS17, 987_120)),
            Playing(A(_airplaneS17, 987_120).WithoutADate())));
        Assert.Null(Achievement2026.Twinsies.DoneBy(Playing(A(_airplaneS17, 1).WithNoScore()),
            Playing(A(_airplaneS17, 1).WithNoScore())));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-010")]
    [InlineData(1_000_000, true, true, true)]
    [InlineData(1_000_000, false, true, false)]
    [InlineData(1_000_000, true, false, false)]
    [InlineData(999_999, true, true, false)]
    public void APerfectCoupleIsAPerfectGameEachBothWithJudgments(int otherScore, bool isOwnJudged, bool isOtherJudged,
        bool isHeld)
    {
        RecapPlayBuilder Finishing(int score, bool isJudged)
        {
            return isJudged ? A(_airplaneD18, score).Judged() : A(_airplaneD18, score);
        }

        Assert.Equal(isHeld ? _airplaneD18.Id : null, Achievement2026.PerfectCouple.DoneBy(
            Playing(Finishing(1_000_000, isOwnJudged)), Playing(Finishing(otherScore, isOtherJudged)))?.Chart!.Id);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-010")]
    [Trait("Verifies", "Y26FEAT-001")]
    public void TheHighestLevelIsToldAndThenTheEarlierWhoeverTheOtherIs()
    {
        var player = Playing(A(_airplaneS17, 987_120), A(_airplaneD18, 950_000, 600), A(_airplaneD18, 960_000, 900));

        var done = Achievement2026.Twinsies.DoneBy(player, Playing(A(_airplaneS17, 987_120)),
            Playing(A(_airplaneD18, 960_000, 900)), Playing(A(_airplaneD18, 950_000, 601)))!;

        Assert.Equal((_airplaneD18.Id, 950_000), (done.Chart!.Id, done.Score));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-010")]
    [Trait("Verifies", "DECK-010")]
    public void NobodyIsTheirOwnTwinNorTheirSecondAccounts()
    {
        var plays = new[] { A(_airplaneS17, 987_120), A(_airplaneS17, 987_120, 1), A(_airplaneD18, 1_000_000).Judged() };
        var first = Playing(plays);
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id).Played(plays.Select(play => play.Build())).Build();

        foreach (var achievement in new[] { Achievement2026.Twinsies, Achievement2026.PerfectCouple })
        {
            Assert.Null(achievement.DoneBy(first, second));
            Assert.Null(achievement.DoneBy(second, first));
        }
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-022")]
    public void SomebodyFinishesASongOnceInASecond()
    {
        var (me, one, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RecapPlayer Finishing(Guid player, params RecapPlayBuilder[] plays) =>
            new RecapPlayerBuilder().WithId(player).Played(plays.Select(play => play.Build()));
        var together = new EverybodyBuilder().With(
            Finishing(me, A(_airplaneS17, 900_001), A(_airplaneS17, 900_005, .4)),
            Finishing(one, A(_airplaneS17, 900_002, .1), A(_airplaneD18, 900_003, .2), A(_airplaneS17, 900_006, 1)),
            Finishing(other, A(_airplaneD18, 900_004, .3))).Build().Crowd.Together;

        Assert.Equal(new int?[] { 900_002, 900_004, 900_006 },
            together.OthersAtTheSameMoment(me, A(_airplaneS17, 900_001)).Select(song => song.Finish.Score));
    }
}
