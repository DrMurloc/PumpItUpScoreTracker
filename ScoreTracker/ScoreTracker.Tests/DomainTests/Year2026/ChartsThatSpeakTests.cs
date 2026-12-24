using System;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class ChartsThatSpeakTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;

    private static Chart ASong(string name, ChartType type, int level)
    {
        return new ChartBuilder().WithSongName(name).WithType(type).WithLevel(level).Build();
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData(20, 21, true)]
    [InlineData(20, 20, false)]
    [InlineData(19, 21, false)]
    public void WhatAreYouDoingUpHereIsAPassThreeLevelsAboveTheFifthHardestOfTwenty(int passes, int hardest, bool isHeld)
    {
        var top = ASong("Digitalis", ChartType.Double, hardest);
        var rest = AMadeUpYear.Charts(passes - 1, 18, ChartType.Double);
        var player = new RecapPlayerBuilder().Passed(rest).Passed(top).Passed(AMadeUpYear.Charts(30, 24));

        var done = Achievement2026.WhatAreYouDoingUpHere.DoneBy(player);

        Assert.Equal(isHeld ? new Achieved(top.Id, 3, null, null) : null, done?.InNumbers());
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData(new[] { 21, 20, 19, 19 }, true)]
    [InlineData(new[] { 21, 20, 19, 19, 19 }, false)]
    public void ItIsMeasuredFromTheFifthHardest(int[] hardest, bool isHeld)
    {
        var player = new RecapPlayerBuilder().Passed(hardest.SelectMany(level => AMadeUpYear.Charts(1, level)))
            .Passed(AMadeUpYear.Charts(20, 18));

        Assert.Equal(isHeld, Achievement2026.WhatAreYouDoingUpHere.DoneBy(player) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-008")]
    public void ACoOpForFiveIsNoLevelFiveAboveThoseForTwo()
    {
        var player = new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(20, 2, ChartType.CoOp))
            .Passed(AMadeUpYear.Charts(1, 5, ChartType.CoOp));

        Assert.Null(Achievement2026.WhatAreYouDoingUpHere.DoneBy(player));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-008")]
    public void TheTypeWithTheBiggerGapIsToldAndThereTheHardestPassWithTheBestScore()
    {
        var doubles = AMadeUpYear.Charts(3, 22, ChartType.Double);
        var player = new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(20, 20)).Passed(AMadeUpYear.Charts(1, 23))
            .Passed(AMadeUpYear.Charts(20, 18, ChartType.Double))
            .Passed(doubles[0], 910_000).Passed(doubles[1], 930_000).Passed(doubles[2], 920_000);

        var done = Achievement2026.WhatAreYouDoingUpHere.DoneBy(player)!;

        Assert.Equal(new Achieved(doubles[1].Id, 4, null, null), done.InNumbers());
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData(ChartType.Double, 27, true)]
    [InlineData(ChartType.Double, 26, false)]
    [InlineData(ChartType.Single, 27, false)]
    public void NowYouCanPlayTheGameIsADoubleAt27(ChartType type, int level, bool isHeld)
    {
        Assert.Equal(isHeld, Achievement2026.NowYouCanPlayTheGame.DoneBy(
            new RecapPlayerBuilder().Passed(ASong("Shub Sothoth", type, level))) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-008")]
    [Trait("Verifies", "Y26FEAT-001")]
    public void TheHighestDoubleIsToldThenTheFirstPassedAndOneWithoutAPlayLast()
    {
        var charts = AMadeUpYear.Charts(3, 28, ChartType.Double);
        var player = new RecapPlayerBuilder().Passed(charts[0]).Played(new[]
        {
            new RecapPlayBuilder().On(charts[2]).Failed(), new RecapPlayBuilder().On(charts[1]),
            new RecapPlayBuilder().On(charts[2]), new RecapPlayBuilder().On(charts[1])
        }.InSessionsOf(2)).Passed(ASong("L (PIU Edit)", ChartType.Double, 27));

        var done = Achievement2026.NowYouCanPlayTheGame.DoneBy(player)!;

        Assert.Equal((charts[1].Id, new DateOnly(2026, 9, 21)), (done.Chart!.Id, done.Day));
        Assert.Null(Achievement2026.NowYouCanPlayTheGame.DoneBy(new RecapPlayerBuilder().Passed(charts[0]))!.Day);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData(12, 0, true)]
    [InlineData(11, 1, false)]
    public void AGrandMashterHoldsMoreThanAQuarterOfTheHardSinglesUnder950000(int mashed, int raised, bool isHeld)
    {
        var singles = AMadeUpYear.Charts(30, 24).Concat(AMadeUpYear.Charts(15, 25)).Concat(AMadeUpYear.Charts(2, 26))
            .ToArray();
        var player = new RecapPlayerBuilder().Passed(singles.Take(mashed), 949_999)
            .Passed(singles.Skip(mashed).Take(raised), 950_000).Passed(AMadeUpYear.Charts(9, 23), 910_000)
            .Passed(AMadeUpYear.Charts(9, 24, ChartType.Double), 910_000);

        var done = Achievement2026.GrandMashter.DoneBy(player, new EverybodyBuilder().WithCharts(singles));

        Assert.Equal(isHeld ? new Achieved(null, mashed, 47, null) : null, done?.InNumbers());
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData(ChartType.Single, 21, .7, 995_000, true)]
    [InlineData(ChartType.Single, 21, .7, 994_999, false)]
    [InlineData(ChartType.Single, 21, .69, 995_000, false)]
    [InlineData(ChartType.Single, 20, .7, 995_000, false)]
    [InlineData(ChartType.Double, 21, .7, 995_000, false)]
    public void BigFeetIsAnSssPlusOnASingleFrom21WhoseSectionsAreSevenTenthsBrackets(ChartType type, int level,
        double brackets, int score, bool isHeld)
    {
        var wall = ASong("Altale", type, level);

        var done = Achievement2026.BigFeetOrInjuredBack.DoneBy(new RecapPlayerBuilder().Passed(wall, score),
            new EverybodyBuilder().WithBrackets(wall, (decimal)brackets));

        Assert.Equal(isHeld ? new Achieved(wall.Id, null, null, score) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-008")]
    public void TheHighestScoreOnAWallIsTold()
    {
        var walls = new[] { ASong("Escape", ChartType.Single, 21), ASong("INVASION", ChartType.Single, 23) };
        var player = new RecapPlayerBuilder().Passed(walls[0], 997_000).Passed(walls[1], 995_500);

        Assert.Equal(walls[0].Id, Achievement2026.BigFeetOrInjuredBack.DoneBy(player,
            walls.Aggregate(new EverybodyBuilder(), (builder, wall) => builder.WithBrackets(wall, .8m)))!.Chart!.Id);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData("Canon D", ChartType.CoOp, 2, true)]
    [InlineData("Canon D", ChartType.CoOp, 3, false)]
    [InlineData("Canon D", ChartType.Double, 23, false)]
    [InlineData("Emperor", ChartType.CoOp, 2, false)]
    public void HandHoldersPassedTheCanonDCoOpForTwo(string song, ChartType type, int level, bool isHeld)
    {
        var chart = ASong(song, type, level);

        Assert.Equal(isHeld, Achievement2026.HandHolders.DoneBy(new RecapPlayerBuilder().Passed(chart)) != null);
        Assert.Null(Achievement2026.HandHolders.DoneBy(new RecapPlayerBuilder().Played(chart, Evening, isBroken: true)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-008")]
    [InlineData("1948", ChartType.Double, 29, true)]
    [InlineData("1948", ChartType.Double, 27, false)]
    [InlineData("1949", ChartType.Double, 29, false)]
    public void AnyRunOf1948D29IsEnoughHoweverItEnded(string song, ChartType type, int level, bool isHeld)
    {
        foreach (var run in new[] { new RecapPlayBuilder().Stopped(), new RecapPlayBuilder().WalkedOff().WithoutADate() })
            Assert.Equal(isHeld, Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge.DoneBy(
                new RecapPlayerBuilder().Played(new RecapPlay[] { run.On(ASong(song, type, level)) })) != null);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-011")]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void NumberOneInTheWorldIsAFirstPlaceInAnyWeek(int place, bool isHeld)
    {
        var chart = ASong("Witch Doctor", ChartType.Single, 21);
        var player = new RecapPlayerBuilder().Passed(chart).Placed(chart, place, 314, 24);

        var done = Achievement2026.TechnicallyNumberOneInTheWorld.DoneBy(player);

        Assert.Equal(isHeld ? new Achieved(chart.Id, 24, 314, null) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-011")]
    [Trait("Verifies", "DECK-011")]
    public void TheFirstPlaceTheFewestShareIsToldAndAPlaceOnPhoenixIsNone()
    {
        var charts = AMadeUpYear.Charts(3, 21);
        var player = new RecapPlayerBuilder().Passed(charts).Placed(charts[0], 1, 900, 2).Placed(charts[1], 1, 120)
            .Placed(charts[2], 1, 300, 5);

        Assert.Equal(charts[1].Id, Achievement2026.TechnicallyNumberOneInTheWorld.DoneBy(player)!.Chart!.Id);
        Assert.Null(Achievement2026.TechnicallyNumberOneInTheWorld.DoneBy(new RecapPlayerBuilder().Passed(charts)
            .Placed(charts[0], 1, mix: MixEnum.Phoenix)));
    }
}
