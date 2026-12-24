using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class OneSessionTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;
    private static readonly Chart[] Charts = AMadeUpYear.Charts(9, 17);

    private static RecapPlayBuilder APass(Chart chart, int score)
    {
        return new RecapPlayBuilder().On(chart).Scoring(score).Judged();
    }

    private static RecapPlayer Replaying(int charts, int score)
    {
        return new RecapPlayerBuilder().Played(Charts.Take(charts).Select(chart => APass(chart, 950_000)).InSessionsOf(20))
            .Played(Charts.Take(charts).Select(chart => APass(chart, score)).InSessionsOf(20, Evening.AddDays(3)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-009")]
    [InlineData(5, 950_001, 5)]
    [InlineData(4, 950_001, null)]
    [InlineData(5, 950_000, null)]
    public void NewShoesBeatFiveOldBestsInOneSession(int charts, int score, int? beaten)
    {
        var done = Achievement2026.NewShoes.DoneBy(Replaying(charts, score));

        Assert.Equal((beaten, beaten == null ? null : (DateOnly?)new DateOnly(2026, 9, 24)), (done?.Number, done?.Day));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-009")]
    public void ATieOrOnlyFailingItSpoilsItAndANewChartOrAWorseSecondTryDoesNot()
    {
        RecapPlayer BeatingFive(params RecapPlayBuilder[] more)
        {
            return new RecapPlayerBuilder().Played(Charts.Take(6).Select(chart => APass(chart, 950_000)).InSessionsOf(20))
                .Played(Charts.Take(5).Select(chart => APass(chart, 960_000)).Concat(more)
                    .InSessionsOf(20, Evening.AddDays(3)));
        }

        var fail = APass(Charts[5], 990_000).Failed();

        Assert.Equal(5, Achievement2026.NewShoes.DoneBy(BeatingFive(APass(Charts[7], 700_000), APass(Charts[0], 700_000)))!
            .Number);
        Assert.Null(Achievement2026.NewShoes.DoneBy(BeatingFive(APass(Charts[5], 950_000))));
        Assert.Null(Achievement2026.NewShoes.DoneBy(BeatingFive(fail)));
        Assert.Equal(6, Achievement2026.NewShoes.DoneBy(BeatingFive(fail, APass(Charts[5], 950_001)))!.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-009")]
    public void PerfectGamesAreLeftOutAndOnlyJudgedPassesBeatAnything()
    {
        var perfect = new RecapPlayerBuilder().Played(Charts.Take(6)
                .Select((chart, i) => APass(chart, i == 5 ? 1_000_000 : 950_000)).InSessionsOf(20))
            .Played(Charts.Take(6).Select((chart, i) => APass(chart, i == 5 ? 900_000 : 960_000))
                .InSessionsOf(20, Evening.AddDays(3)));
        var unjudged = new RecapPlayerBuilder().Played(Charts.Take(5).Select(chart => APass(chart, 950_000)).InSessionsOf(20))
            .Played(Charts.Take(5).Select((chart, i) => i == 0
                ? new RecapPlayBuilder().On(chart).Scoring(960_000)
                : APass(chart, 960_000)).InSessionsOf(20, Evening.AddDays(3)));

        Assert.Equal(5, Achievement2026.NewShoes.DoneBy(perfect)!.Number);
        Assert.Null(Achievement2026.NewShoes.DoneBy(unjudged));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-009")]
    [InlineData(940_000, false)]
    [InlineData(960_000, true)]
    public void TheOldBestIsTheBestPassNotTheLastOneAndNoFail(int score, bool isHeld)
    {
        var charts = Charts.Take(5).ToArray();
        var player = new RecapPlayerBuilder().Played(charts.Select(chart => APass(chart, 950_000)).InSessionsOf(20))
            .Played(charts.Select(chart => APass(chart, 990_000).Failed()).Concat(charts.Select(chart => APass(chart, 900_000)))
                .InSessionsOf(20, Evening.AddDays(2)))
            .Played(charts.Select(chart => APass(chart, score)).InSessionsOf(20, Evening.AddDays(4)));

        Assert.Equal(isHeld, Achievement2026.NewShoes.DoneBy(player) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-009")]
    public void TheSessionWithTheMostChartsIsToldAndThenTheEarlierOne()
    {
        var player = new RecapPlayerBuilder().Played(Charts.Take(6).Select(chart => APass(chart, 950_000)).InSessionsOf(20));
        for (var night = 1; night <= 3; night++)
            player.Played(Charts.Take(night == 1 ? 5 : 6).Select(chart => APass(chart, 950_000 + night))
                .InSessionsOf(20, Evening.AddDays(night)));

        var done = Achievement2026.NewShoes.DoneBy(player)!;

        Assert.Equal((new DateOnly(2026, 9, 23), 6), (done.Day, done.Number));
    }

    private static RecapPlayer Climbing(params (ChartType Type, int Level)[] songs)
    {
        return new RecapPlayerBuilder().Played(songs
            .Select(song => new RecapPlayBuilder().On(AMadeUpYear.Charts(1, song.Level, song.Type)[0]).Failed())
            .InSessionsOf(100));
    }

    private static (ChartType Type, int Level)[] Levels(params int[] levels)
    {
        return levels.Select((level, i) => (i % 2 == 0 ? ChartType.Single : ChartType.Double, level)).ToArray();
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-009")]
    [InlineData(new[] { 15, 15, 16, 17, 18, 19, 20, 20 }, 15, 6)]
    [InlineData(new[] { 15, 16, 17, 18, 19, 19, 20 }, null, null)]
    [InlineData(new[] { 15, 16, 17, 19, 20, 21, 22 }, null, null)]
    [InlineData(new[] { 23, 24, 25, 26, 27, 28, 29, 3 }, 23, 7)]
    public void AStairwayIsSixSongsEachOneLevelHigherPassedOrNot(int[] levels, int? from, int? songs)
    {
        var done = Achievement2026.StairwayToHeaven.DoneBy(Climbing(Levels(levels)));

        Assert.Equal((from, songs), ((int?)done?.Chart!.Level, done?.Number));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-009")]
    public void ACoOpBreaksTheClimbAndSoDoesGoingHome()
    {
        Assert.Null(Achievement2026.StairwayToHeaven.DoneBy(Climbing(Levels(1, 2, 3).Append((ChartType.CoOp, 4))
            .Concat(Levels(5, 6, 7)).ToArray())));
        Assert.Null(Achievement2026.StairwayToHeaven.DoneBy(new RecapPlayerBuilder().Played(
            Enumerable.Range(15, 6).Select(level => new RecapPlayBuilder().On(AMadeUpYear.Charts(1, level)[0])).InSessionsOf(3))));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-009")]
    public void TheLongestClimbIsToldAndThenTheEarlierOne()
    {
        var player = new RecapPlayerBuilder();
        foreach (var (night, from, songs) in new[] { (0, 5, 6), (1, 9, 7), (2, 12, 7) })
            player.Played(Enumerable.Range(from, songs)
                .Select(level => new RecapPlayBuilder().On(AMadeUpYear.Charts(1, level)[0]))
                .InSessionsOf(100, Evening.AddDays(night)));

        var done = Achievement2026.StairwayToHeaven.DoneBy(player)!;

        Assert.Equal((9, 7, new DateOnly(2026, 9, 22)), ((int)done.Chart!.Level, done.Number, done.Day));
    }
}
