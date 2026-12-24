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

public sealed class ScoresAndPlatesTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;

    private readonly Chart _coOp = new ChartBuilder().WithSongName("Emperor").WithType(ChartType.CoOp).WithLevel(3).Build();
    private readonly Chart _d21 = new ChartBuilder().WithSongName("Slam").WithType(ChartType.Double).WithLevel(21).Build();
    private readonly Chart _s18 = new ChartBuilder().WithSongName("Slam").WithLevel(18).Build();
    private readonly Chart _s2 = new ChartBuilder().WithSongName("T.B.H").WithLevel(2).Build();

    private static RecapPlayer Passing(params (Chart Chart, int Score)[] passes)
    {
        return new RecapPlayerBuilder().Played(passes.Select(pass => new RecapPlayBuilder().On(pass.Chart).Scoring(pass.Score))
            .InSessionsOf(100));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(1_000_000, true)]
    [InlineData(999_999, false)]
    public void ACoolMillionIsAPassWithAMillion(int score, bool isHeld)
    {
        Assert.Equal(isHeld, Achievement2026.ACoolMillion.DoneBy(Passing((_s18, score))) != null);
        Assert.Equal(isHeld, Achievement2026.ACoolMillion.DoneBy(new RecapPlayerBuilder().Passed(_s18, score)) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-004")]
    [Trait("Verifies", "Y26FEAT-001")]
    public void TheHighestLevelIsToldTheEarlierOfTwoAndACoOpOnlyWhenThereIsNothingElse()
    {
        var another18 = new ChartBuilder().WithSongName("Conflict").WithLevel(18).Build();
        var player = Passing((_coOp, 1_000_000), (_s2, 1_000_000), (_s18, 990_000), (_s18, 1_000_000), (another18, 1_000_000));

        var done = Achievement2026.ACoolMillion.DoneBy(player)!;

        Assert.Equal((_s18.Id, new DateOnly(2026, 9, 21)), (done.Chart!.Id, done.Day));
        Assert.Equal(_s2.Id, Achievement2026.ACoolMillion.DoneBy(Passing((_coOp, 1_000_000), (_s2, 1_000_000)))!.Chart!.Id);
        Assert.Equal(_coOp.Id, Achievement2026.ACoolMillion.DoneBy(Passing((_coOp, 1_000_000)))!.Chart!.Id);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(1, 0, 0, 0, true)]
    [InlineData(2, 0, 0, 0, false)]
    [InlineData(1, 1, 0, 0, false)]
    [InlineData(1, 0, 1, 0, false)]
    [InlineData(1, 0, 0, 1, false)]
    [InlineData(0, 0, 0, 0, false)]
    public void OneSingleGreatIsOneGreatAndEveryOtherNotePerfect(int greats, int goods, int bads, int misses, bool isHeld)
    {
        RecapPlayer OnA(Chart chart)
        {
            return new RecapPlayerBuilder().Played(new RecapPlay[]
                { new RecapPlayBuilder().On(chart).Judged(999, greats, goods, bads, misses) });
        }

        Assert.Equal(isHeld ? _s18.Id : null, Achievement2026.OneSingleGreat.DoneBy(OnA(_s18))?.Chart!.Id);
        Assert.Null(Achievement2026.OneSingleGreat.DoneBy(OnA(_coOp)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(995_000, 5, true)]
    [InlineData(994_999, 5, false)]
    [InlineData(999_999, 5, true)]
    [InlineData(1_000_000, 5, false)]
    [InlineData(998_000, 4, false)]
    public void AnyDayNowIsFivePlaysAndABestOneStepShort(int best, int plays, bool isHeld)
    {
        RecapPlayer OnA(Chart chart)
        {
            return new RecapPlayerBuilder().Passed(chart, best).Played(new[]
            {
                new RecapPlayBuilder().On(chart).Stopped(), new RecapPlayBuilder().On(chart).WalkedOff(),
                new RecapPlayBuilder().On(chart).Failed(), new RecapPlayBuilder().On(chart).WithoutADate(),
                new RecapPlayBuilder().On(chart).Scoring(best)
            }.TakeLast(plays).InSessionsOf(9));
        }

        var done = Achievement2026.AnyDayNow.DoneBy(OnA(_s18));

        Assert.Equal(isHeld ? new Achieved(_s18.Id, plays, null, best) : null, done?.InNumbers());
        Assert.Null(Achievement2026.AnyDayNow.DoneBy(OnA(_coOp)));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-004")]
    public void TheMostPlayedIsToldAndThenTheBetterScore()
    {
        var charts = AMadeUpYear.Charts(3, 18);
        var player = new RecapPlayerBuilder().Passed(charts[0], 999_000).Passed(charts[1], 995_100)
            .Passed(charts[2], 996_100)
            .Played(AMadeUpYear.Plays(17, i => charts[i < 5 ? 0 : i < 11 ? 1 : 2]).InSessionsOf(100));

        Assert.Equal(charts[2].Id, Achievement2026.AnyDayNow.DoneBy(player)!.Chart!.Id);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(998_899, true)]
    [InlineData(998_898, false)]
    [InlineData(100_001, true)]
    public void TacoCatIsASixDigitScoreThatReadsTheSameBackward(int score, bool isHeld)
    {
        Assert.Equal(isHeld ? score : null, Achievement2026.TacoCat.DoneBy(Passing((_s18, score)))?.Score);
        Assert.Null(Achievement2026.TacoCat.DoneBy(new RecapPlayerBuilder().Played(new RecapPlay[]
            { new RecapPlayBuilder().On(_s18).Scoring(score).Failed() })));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-004")]
    public void TheHighestOfThemIsToldAlsoWhenItIsNoLongerTheBest()
    {
        var done = Achievement2026.TacoCat.DoneBy(Passing((_s18, 959_959), (_d21, 912_219), (_s18, 991_000)))!;

        Assert.Equal((_s18.Id, 959_959), (done.Chart!.Id, done.Score));
        Assert.Equal(_d21.Id,
            Achievement2026.TacoCat.DoneBy(Passing((_s18, 977_779), (_d21, 977_779)))!.Chart!.Id);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(499_999, true)]
    [InlineData(500_000, false)]
    public void HowLowCanYouGoIsAPassWithAnF(int score, bool isHeld)
    {
        Assert.Equal(isHeld, Achievement2026.HowLowCanYouGo.DoneBy(Passing((_s18, score))) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-004")]
    public void TheLowestPassIsToldAndAFailIsNoPass()
    {
        var player = new RecapPlayerBuilder().Played(new[]
        {
            new RecapPlayBuilder().On(_s18).Scoring(120_000).Failed(), new RecapPlayBuilder().On(_s18).Scoring(480_000),
            new RecapPlayBuilder().On(_s2).Scoring(330_000)
        }.InSessionsOf(9));

        var done = Achievement2026.HowLowCanYouGo.DoneBy(player)!;

        Assert.Equal((_s2.Id, 330_000), (done.Chart!.Id, done.Score));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(10, 0, true)]
    [InlineData(9, 0, false)]
    [InlineData(10, 1, false)]
    public void NoArrowLeftBehindIsTenBadsAndNoMiss(int bads, int misses, bool isHeld)
    {
        var player = new RecapPlayerBuilder().Played(new RecapPlay[]
            { new RecapPlayBuilder().On(_coOp).Judged(900, 50, 40, bads, misses) });

        Assert.Equal(isHeld ? bads : null, Achievement2026.NoArrowLeftBehind.DoneBy(player)?.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-004")]
    public void TheMostBadsAreToldAndALostRunSaysNothing()
    {
        var player = new RecapPlayerBuilder().Played(new[]
        {
            new RecapPlayBuilder().On(_d21).Judged(900, 50, 40, 40, 0).Failed(),
            new RecapPlayBuilder().On(_d21).Judged(900, 50, 40, 11, 0), new RecapPlayBuilder().On(_s2).Judged(900, 50, 40, 12, 0)
        }.InSessionsOf(9));

        var done = Achievement2026.NoArrowLeftBehind.DoneBy(player)!;

        Assert.Equal((_s2.Id, 12), (done.Chart!.Id, done.Number));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(8, true)]
    [InlineData(7, false)]
    public void DinnerForEightIsEveryPlateOnSomePassBeatenSinceOrNot(int plates, bool isHeld)
    {
        var passes = Enum.GetValues<PhoenixPlate>().Take(plates - 1)
            .Select(plate => new RecapPlayBuilder().On(_d21).WithPlate(plate))
            .Append(new RecapPlayBuilder().On(_d21).WithPlate(PhoenixPlate.PerfectGame).Failed());
        var player = new RecapPlayerBuilder().Played(passes.InSessionsOf(100))
            .Passed(_d21, 1_000_000, plate: Enum.GetValues<PhoenixPlate>()[plates - 1]);

        Assert.Equal(isHeld, Achievement2026.DinnerForEight.DoneBy(player) != null);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-004")]
    [InlineData(500_000, true)]
    [InlineData(499_999, false)]
    public void TheFullReportCardIsAllSixteenGradesOfPhoenix2(int theD, bool isHeld)
    {
        var lowest = new List<int>
        {
            100_000, theD, 600_000, 700_000, 800_000, 900_000, 920_000, 940_000, 950_000, 960_000, 970_000, 975_000,
            980_000, 985_000, 990_000, 995_000
        };

        Assert.Equal(isHeld,
            Achievement2026.TheFullReportCard.DoneBy(Passing(lowest.Select(score => (_s18, score)).ToArray())) != null);
    }
}
