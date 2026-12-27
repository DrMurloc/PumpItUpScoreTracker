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

public sealed class KindsOfYearTests
{
    private static readonly DateTimeOffset InJuly = new(2026, 7, 9, 19, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearsAgo = new(2023, 4, 2, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InMay = new(2026, 5, 2, 0, 0, 0, TimeSpan.Zero);
    private static readonly Chart[] Songs = AMadeUpYear.Charts(300, 17);
    private static readonly Chart Conflict = new ChartBuilder().WithSongName("Conflict").WithLevel(21).Build();

    private static WhatHappened WhatHappenedTo(RecapPlayer player, params RecapPlayer[] others)
    {
        return WhatHappenedTo(player, null, others);
    }

    private static WhatHappened WhatHappenedTo(RecapPlayer player, KindOfYear2026? before, params RecapPlayer[] others)
    {
        var crowd = new EverybodyBuilder().With(others).With(player).Build().Crowd;
        return crowd.Kinds.Of(new TheirYear(new PlayersYear(player, crowd)), before);
    }

    private static KindOfYear2026 KindOf(RecapPlayer player, params RecapPlayer[] others)
    {
        return WhatHappenedTo(player, others).Kind;
    }

    private static RecapPlayerBuilder Somebody()
    {
        return new RecapPlayerBuilder().FirstSeen(YearsAgo);
    }

    private static RecapPlayerBuilder Passing(int charts, int oldOnes, int onPhoenix = 100, int? score = 950_000)
    {
        return Somebody().Passed(Songs.Take(onPhoenix), mix: MixEnum.Phoenix)
            .Played(AMadeUpYear.Plays(Math.Max(50, charts), i => Songs[onPhoenix - oldOnes + Math.Min(i, charts - 1)]).InSessionsOf(50))
            .Passed(Songs.Skip(onPhoenix - oldOnes).Take(charts), score);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-009")]
    public void SomebodyWhoOnlyLookedInHasACameo()
    {
        var player = Somebody().Passed(Songs, mix: MixEnum.Phoenix).Played(Conflict, InJuly).Passed(Conflict).Build();

        Assert.Equal(new WhatHappened.TheCameo(1, 1, 300, false), WhatHappenedTo(player));
    }

    [Theory]
    [Trait("Verifies", "Y26-004")]
    [InlineData(1, true, true, true)]
    [InlineData(0, true, true, false)]
    [InlineData(9, false, true, false)]
    [InlineData(9, true, false, false)]
    public void ACameoWentBackToPhoenixWhenTheyPlayedItOnADayAfterTheirLastOnPhoenix2(int daysAfter, bool hasADateOnPhoenix2,
        bool hasADateOnPhoenix, bool wentBack)
    {
        var player = Somebody().Played(Conflict, InJuly, hasADateOnPhoenix2).Passed(Songs, mix: MixEnum.Phoenix)
            .Played(Songs[0], InJuly.AddDays(daysAfter).AddHours(1), hasADateOnPhoenix, mix: MixEnum.Phoenix);

        Assert.Equal(wentBack, Assert.IsType<WhatHappened.TheCameo>(WhatHappenedTo(player)).WentBackToPhoenix);
    }

    private static RecapPlayerBuilder WithoutTheirPlayHistory(int passesOnPhoenix2)
    {
        return Somebody().Passed(Songs.Skip(100).Take(passesOnPhoenix2));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-009")]
    public void BestScoresOnPhoenix2AloneAreNeitherADebutOnRiseNorAYearOnPhoenixAlone()
    {
        var onPhoenix2 = Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(WithoutTheirPlayHistory(1)));
        var stayingOnPhoenix = AMadeUpYear.Plays(12, i => Songs[i]).InSessionsOf(4, InJuly);
        var onBoth = WithoutTheirPlayHistory(20).Passed(Songs.Take(20), mix: MixEnum.Phoenix).Played(stayingOnPhoenix, MixEnum.Phoenix);

        Assert.Equal((true, null), (onPhoenix2.WasHereBefore, onPhoenix2.PlaceAmongRisePlayers));
        Assert.Equal(new WhatHappened.NewGround(20, 20), WhatHappenedTo(onBoth));
        Assert.Equal(KindOfYear2026.TheHoldout, KindOf(Somebody().Passed(Songs.Take(20), mix: MixEnum.Phoenix)
            .Played(stayingOnPhoenix, MixEnum.Phoenix)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-009")]
    [Trait("Verifies", "Y26TYPE-010")]
    [InlineData(0, KindOfYear2026.TheCrossover)]
    [InlineData(1, KindOfYear2026.TheDebut)]
    public void ABestScoreOnPhoenix2IsAChartOnAPadThisYear(int passesOnPhoenix2, KindOfYear2026 kind)
    {
        var player = WithoutTheirPlayHistory(passesOnPhoenix2).WithAScoreOn(MixEnum.XX, Conflict)
            .Played(Songs[0], InMay, mix: MixEnum.Rise).Passed(Songs[0], mix: MixEnum.Rise);

        Assert.Equal(kind, KindOf(player));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-009")]
    public void AFailOnRiseIsNoPlaceAmongThoseWhoBroughtRiseScores()
    {
        var debut = Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(Somebody().Passed(Songs[0], mix: MixEnum.Phoenix)
            .Played(Conflict, InMay, isBroken: true, mix: MixEnum.Rise)));

        Assert.Null(debut.PlaceAmongRisePlayers);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-009")]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void WhoeverOnlyPlaysRiseHasADebutAndTheirPlaceAmongThoseWhoBroughtRiseScores(MixEnum mix)
    {
        RecapPlayerBuilder OnAKeyboard(int day, MixEnum on = MixEnum.Rise) => new RecapPlayerBuilder().FirstSeen(InMay)
            .Played(Conflict, InMay.AddDays(day), mix: on).Passed(Conflict, mix: on);

        var debut = Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(OnAKeyboard(9, mix), OnAKeyboard(4), OnAKeyboard(12), OnAKeyboard(2)));

        Assert.Equal((false, 3), (debut.WasHereBefore, debut.PlaceAmongRisePlayers));
        Assert.True(Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(OnAKeyboard(9).FirstSeen(YearsAgo))).WasHereBefore);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-010")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AnOldCollectionOnPhoenixIsNoChartOnAPadThisYear(bool wasPlayedThisYear, bool isACrossover)
    {
        var onPhoenix = AMadeUpYear.Plays(20, i => Songs[i]).Select(play => wasPlayedThisYear ? play : play.WithoutADate()).InSessionsOf(60);
        var player = Somebody().Played(AMadeUpYear.Plays(14, i => Songs[i]).InSessionsOf(60), MixEnum.Rise).Passed(Songs.Take(14), mix: MixEnum.Rise)
            .Played(onPhoenix, MixEnum.Phoenix).Passed(Songs.Take(20), mix: MixEnum.Phoenix);

        Assert.Equal(isACrossover, WhatHappenedTo(player) is WhatHappened.TheCrossover);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-010")]
    [InlineData(14, 0, true)]
    [InlineData(50, 49, true)]
    [InlineData(50, 50, false)]
    [InlineData(49, 10, false)]
    public void FromThePadToTheKeyboardIsACrossover(int onRise, int onAPad, bool isACrossover)
    {
        var player = Somebody().WithAScoreOn(MixEnum.XX, Conflict)
            .Played(AMadeUpYear.Plays(onRise - 5, i => Songs[i]).InSessionsOf(60), MixEnum.Rise)
            .Played(AMadeUpYear.Plays(5, i => Songs[onRise - 5 + i]).InSessionsOf(60), MixEnum.RiseArcade)
            .Passed(Songs.Take(onRise - 5), mix: MixEnum.Rise).Passed(Songs.Skip(onRise - 5).Take(5), mix: MixEnum.RiseArcade)
            .Played(AMadeUpYear.Plays(onAPad, i => Songs[i]).InSessionsOf(60)).Build();

        var what = WhatHappenedTo(player);

        Assert.Equal(isACrossover, what is WhatHappened.TheCrossover);
        if (isACrossover) Assert.Equal(new WhatHappened.TheCrossover(onRise, onAPad > 0), what);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-010")]
    public void WithoutAPadScoreOnRecordThereIsNothingToCrossOverFrom()
    {
        Assert.Equal(KindOfYear2026.TheDebut, KindOf(new RecapPlayerBuilder().Played(Conflict, InMay, mix: MixEnum.Rise)
            .Passed(Conflict, mix: MixEnum.Rise)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [InlineData(25, KindOfYear2026.TheRebuild)]
    [InlineData(24, KindOfYear2026.TheMarathon)]
    [InlineData(21, KindOfYear2026.TheMarathon)]
    [InlineData(20, KindOfYear2026.NewGround)]
    public void HalfOldChartsAreARebuildAndSixtyPercentNewOnesNewGround(int oldOnesOfFifty, KindOfYear2026 kind)
    {
        Assert.Equal(kind, KindOf(Passing(50, oldOnesOfFifty)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-011")]
    public void ARebuildTellsHowManyCameBackAndHowManyCameBackBetter()
    {
        var player = Somebody().Passed(Songs.Take(100), mix: MixEnum.Phoenix)
            .Played(AMadeUpYear.Plays(50, i => Songs[i]).InSessionsOf(25)).Passed(Songs.Take(30), 940_000)
            .Passed(Songs.Skip(30).Take(20), 960_000).Build();

        var rebuild = Assert.IsType<WhatHappened.TheRebuild>(WhatHappenedTo(player, KindOfYear2026.TheRebuild));

        Assert.Equal((50, 20), (rebuild.WonBack, rebuild.Better));
        Assert.Equal([25, 50], rebuild.ByDay.Select(day => day.Count));
        Assert.Equal(new WhatHappened.NewGround(40, 50), WhatHappenedTo(Passing(50, 10)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [InlineData(20, 12, true)]
    [InlineData(20, 11, false)]
    [InlineData(19, 19, false)]
    public void WinningSixtyPercentOfTwentyRematchesIsAnUpgrade(int rematches, int won, bool isAnUpgrade)
    {
        var player = Passing(50, 0).Passed(Songs.Take(won), 960_000).Passed(Songs.Skip(won).Take(rematches - won), 940_000)
            .Build();

        var what = WhatHappenedTo(player);

        Assert.Equal(isAnUpgrade, what is WhatHappened.TheUpgrade);
        if (what is WhatHappened.TheUpgrade upgrade)
            Assert.Equal((rematches, won, rematches), (upgrade.ReplayedCharts, upgrade.BeatenScores, upgrade.PointsGained.Count));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [InlineData(8, true)]
    [InlineData(7, false)]
    public void EightFailsOnOneChartAreAGrudgeMatch(int fails, bool isAGrudge)
    {
        var lost = AMadeUpYear.Plays(fails, _ => Conflict).Select(play => play.Failed());
        var stopped = AMadeUpYear.Plays(5, _ => Conflict).Select(play => play.Stopped());
        var player = Somebody().Played(lost.Concat(stopped).Concat(AMadeUpYear.Plays(50, i => Songs[i])).InSessionsOf(100))
            .Played(Conflict, AMadeUpYear.AMondayEvening.AddDays(3)).Build();

        var what = WhatHappenedTo(player);

        Assert.Equal(isAGrudge, what is WhatHappened.TheGrudgeMatch);
        if (what is WhatHappened.TheGrudgeMatch grudge)
            Assert.Equal((Conflict.Id, 8, 1), (grudge.ChartId, grudge.Passes.Count(isPassed => !isPassed), grudge.Passes.Count(isPassed => isPassed)));
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    public void OfAThousandTriesAndMoreTheLastThousandAreKept()
    {
        var player = Somebody().Played(AMadeUpYear.Plays(1_004, _ => Conflict).Select(play => play.Failed())
                .Concat(AMadeUpYear.Plays(1, _ => Conflict)).Concat(AMadeUpYear.Plays(50, i => Songs[i])).InSessionsOf(2_000));

        var grudge = Assert.IsType<WhatHappened.TheGrudgeMatch>(WhatHappenedTo(player.Build()));

        Assert.Equal((1_000, true), (grudge.Passes.Count, grudge.Passes[^1]));
    }

    private static RecapPlayerBuilder PlayingOn(IEnumerable<int> days, int songs = 10, Func<int, Chart>? chart = null)
    {
        return Somebody().Played(days.SelectMany((day, i) => AMadeUpYear.Plays(songs, song => (chart ?? (_ => Songs[song]))(i))
            .InSessionsOf(songs, InJuly.AddDays(day))));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [Trait("Verifies", "Y26TYPE-013")]
    [InlineData(28, 4, 5, true)]
    [InlineData(27, 4, 5, false)]
    [InlineData(28, 3, 10, false)]
    [InlineData(28, 4, 4, false)]
    public void AMonthAwayAndThenFourDaysAndTwentySongsIsAComeback(int daysAway, int daysAfter, int songs, bool isAComeback)
    {
        var days = Enumerable.Range(0, 4).Concat(Enumerable.Range(3 + daysAway, daysAfter));
        var player = Somebody().Played(days.SelectMany(day => AMadeUpYear.Plays(day < 4 ? 20 : songs, i => Songs[i])
            .InSessionsOf(20, InJuly.AddDays(day)))).Build();
        var steadier = PlayingOn(Enumerable.Range(0, 60), 1);

        var what = WhatHappenedTo(player, steadier, steadier.WithId(Guid.NewGuid()));

        Assert.Equal(isAComeback, what is WhatHappened.TheComeback);
        if (what is WhatHappened.TheComeback comeback)
            Assert.Equal((28, new DateOnly(2026, 8, 9), 20), (comeback.DaysAway, comeback.BackOn, comeback.PlaysSince));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-013")]
    [Trait("Verifies", "Y26TYPE-015")]
    public void ABreakFromOneGameOnlyIsNoComebackAndADayScoresCameInIsNoDayPlayed()
    {
        var days = new[] { 0, 1, 2, 42, 43, 44, 45 };
        var onPhoenixMeanwhile = new RecapPlayBuilder().On(Conflict).At(InJuly.AddDays(20));

        Assert.Equal(KindOfYear2026.TheComeback, KindOf(PlayingOn(days)));
        Assert.Equal(KindOfYear2026.TheComeback, KindOf(PlayingOn(days)
            .Played(new[] { onPhoenixMeanwhile.WithoutADate().Build() }, MixEnum.Phoenix)));
        Assert.NotEqual(KindOfYear2026.TheComeback, KindOf(PlayingOn(days)
            .Played(new[] { new RecapPlayBuilder().On(Conflict).At(InJuly.AddDays(20)).Build() }, MixEnum.Phoenix)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-015")]
    [InlineData("2026-08-02T01:00Z", "2026-08-29T23:00Z", true)]
    [InlineData("2026-08-01T23:00Z", "2026-08-29T01:00Z", false)]
    public void TheDaysAwayGoFromOneDayOfTheirOwnToAnother(string lastSong, string firstSongBack, bool isAComeback)
    {
        var back = DateTimeOffset.Parse(firstSongBack);
        RecapPlay At(DateTimeOffset at) => new RecapPlayBuilder().On(Conflict).At(at);

        var what = WhatHappenedTo(Somebody().Played(EveningsOverMidnightInUtc(4, 10)).Played([At(DateTimeOffset.Parse(lastSong))])
            .Played(Enumerable.Range(0, 40).Select(i => At(back.AddDays(i / 10).AddMinutes(i % 10)))));

        Assert.Equal(isAComeback, what is WhatHappened.TheComeback);
        if (what is WhatHappened.TheComeback comeback) Assert.Equal((28, new DateOnly(2026, 8, 29), 40), (comeback.DaysAway, comeback.BackOn, comeback.PlaysSince));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-013")]
    public void TheDaysAndPlaysAfterAComebackCountOnBothGames()
    {
        var player = PlayingOn([0, 1, 2, 42, 43, 44]).Played(new RecapPlay[]
            { new RecapPlayBuilder().On(Conflict).At(InJuly.AddDays(50)) }, MixEnum.Phoenix).Build();

        Assert.Equal(31, Assert.IsType<WhatHappened.TheComeback>(WhatHappenedTo(player)).PlaysSince);
    }

    private static readonly IReadOnlyDictionary<int, Chart> OfLevel =
        Enumerable.Range(10, 10).ToDictionary(level => level, level => AMadeUpYear.Charts(1, level)[0]);

    private static RecapPlayerBuilder Climbing(int daysApart, params int[] levels)
    {
        return PlayingOn(Enumerable.Range(0, levels.Length).Select(i => i * daysApart), 10, session => OfLevel[levels[session]]);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [Trait("Verifies", "Y26TYPE-013")]
    [InlineData(new[] { 14, 15, 14, 15, 16, 17 }, 12, true)]
    [InlineData(new[] { 14, 15, 14, 15, 16, 16 }, 12, false)]
    [InlineData(new[] { 14, 15, 14, 15, 16, 17 }, 11, false)]
    public void TwoLevelsAboveTheFirstThreeSessionsIsAClimb(int[] levels, int daysApart, bool isAClimb)
    {
        var steadier = PlayingOn(Enumerable.Range(0, 60), 1);

        var what = WhatHappenedTo(Climbing(daysApart, levels), steadier);

        Assert.Equal(isAClimb, what is WhatHappened.TheClimb);
        if (what is WhatHappened.TheClimb climb)
            Assert.Equal((ChartType.Single, 15, 17, 6), (climb.Type, climb.From, climb.To, climb.ByDay.Count));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-013")]
    public void AClimbStartsAtTheTenthPassAtTheEarliest()
    {
        var sessions = new[] { (14, 2), (14, 2), (14, 2), (16, 4), (17, 30), (17, 30) };
        var player = Somebody().Played(sessions.SelectMany((session, i) => AMadeUpYear.Plays(session.Item2, _ => OfLevel[session.Item1])
            .InSessionsOf(40, InJuly.AddDays(20 * i)))).Build();

        Assert.NotEqual(KindOfYear2026.TheClimb, KindOf(player));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-011")]
    public void SessionsOfCoOpsAloneAreNoStartOfAClimb()
    {
        var coOp = AMadeUpYear.Charts(1, 2, ChartType.CoOp)[0];
        var player = PlayingOn(Enumerable.Range(0, 7).Select(i => i * 12), 10,
            session => session == 0 ? coOp : OfLevel[new[] { 12, 12, 15, 15, 16, 17 }[session - 1]]).Build();

        Assert.Equal((15, 17), Assert.IsType<WhatHappened.TheClimb>(WhatHappenedTo(player, KindOfYear2026.TheClimb)) is var climb
            ? (climb.From, climb.To)
            : default);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void TheMostDaysOfFifteenPercentAreAMarathon(int peopleAhead, bool isAMarathon)
    {
        RecapPlayerBuilder Days(int count) => PlayingOn(Enumerable.Range(0, count), 5, _ => Conflict);
        var others = Enumerable.Range(0, 19).Select(i => Days(i < peopleAhead ? 13 : 11).Build()).ToArray();

        Assert.Equal(isAMarathon, WhatHappenedTo(Days(12), others) is WhatHappened.TheMarathon { Days.Count: 12 });
    }

    private static IEnumerable<RecapPlay> EveningsOverMidnightInUtc(int evenings, int songs, int month = 7)
    {
        var first = new DateTimeOffset(2026, month, 14, 23, 0, 0, TimeSpan.Zero);
        return Enumerable.Range(0, evenings * songs).Select(i => new RecapPlayBuilder().On(Conflict)
            .At(first.AddDays(2 * (i / songs)).AddMinutes(120.0 * (i % songs) / songs)).Build());
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-011")]
    [InlineData(12, false)]
    [InlineData(13, true)]
    public void AMarathonIsOfThePlayersOwnDaysHoweverManyDatesTheyHaveInUtc(int evenings, bool isAMarathon)
    {
        var others = Enumerable.Range(0, 19).Select(i => PlayingOn(Enumerable.Range(0, i < 3 ? 13 : 11), 5, _ => Conflict).Build()).ToArray();

        var what = WhatHappenedTo(Somebody().Played(EveningsOverMidnightInUtc(evenings, 5)), others);

        Assert.Equal(isAMarathon, what is WhatHappened.TheMarathon);
        if (what is WhatHappened.TheMarathon marathon) Assert.Equal(evenings, marathon.Days.Count);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-012")]
    public void TheKindWithTheBetterPlaceAmongThoseItIsTrueForWins()
    {
        var fails = AMadeUpYear.Plays(8, _ => Conflict).Select(play => play.Failed()).InSessionsOf(8, InJuly);
        var moreOfARebuild = Enumerable.Range(0, 3).Select(_ => Passing(50, 40).Build()).ToArray();
        var player = Passing(50, 30).Played(fails);

        Assert.Equal(KindOfYear2026.TheGrudgeMatch, KindOf(player, moreOfARebuild));
        Assert.Equal(KindOfYear2026.TheRebuild, KindOf(player));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-012")]
    public void WhoTiesTakesTheMiddleOfTheirPlaces()
    {
        RecapPlayerBuilder Failing(int times) => Passing(50, 30).Played(AMadeUpYear.Plays(times, _ => Conflict)
            .Select(play => play.Failed()).InSessionsOf(50, InJuly));
        var steadier = PlayingOn(Enumerable.Range(0, 60), 1).Build();

        Assert.Equal(KindOfYear2026.TheRebuild, KindOf(Failing(8), Failing(8), steadier));
        Assert.Equal(KindOfYear2026.TheGrudgeMatch, KindOf(Failing(8), Failing(8), Passing(50, 30), steadier));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-013")]
    public void WhenTheWinnerDoesNotHoldNoOtherTrueOneIsTried()
    {
        var fails = AMadeUpYear.Plays(8, _ => Conflict).Select(play => play.Failed()).InSessionsOf(8, InJuly);
        var worse = Enumerable.Range(0, 3).Select(_ => Somebody().Played(AMadeUpYear.Plays(59, i => i < 9 ? Conflict : Songs[i])
            .Select((play, i) => i < 9 ? play.Failed() : play).InSessionsOf(59)).Build()).ToArray();

        var player = Passing(50, 30, 99).Played(fails).FirstSeen(InMay).Build();

        Assert.Equal(KindOfYear2026.TheRebuild, WhatHappenedTo(player, worse).Kind);
        Assert.Equal(KindOfYear2026.TheRebuild, WhatHappenedTo(Passing(20, 10, 20).Played(fails), worse).Kind);
        Assert.Equal((KindOfYear2026.TheDebut, true), WhatHappenedTo(Passing(50, 10, 19).Played(fails), worse) is WhatHappened.TheDebut debut
            ? (debut.Kind, debut.WasHereBefore)
            : default);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-013")]
    [InlineData(50, true)]
    [InlineData(49, false)]
    public void ABreakthroughTakesFiftyPassesOnPhoenix(int passes, bool holds)
    {
        var player = Somebody().Passed(Songs.Take(passes), mix: MixEnum.Phoenix)
            .Played(AMadeUpYear.Plays(50, _ => Conflict).InSessionsOf(50)).Passed(Conflict).Build();

        var what = WhatHappenedTo(player);

        Assert.Equal(holds, what is WhatHappened.TheBreakthrough);
        if (what is WhatHappened.TheBreakthrough higher)
            Assert.Equal((ChartType.Single, 17, 21, Conflict.Id), (higher.Type, higher.Before, higher.Now, higher.FirstChartId));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-016")]
    public void AnOldPassCountsAtTheLevelPhoenixGaveItAlsoWhenTheChartIsGone()
    {
        var onPhoenix = AMadeUpYear.Charts(50, 20, ChartType.Double);
        var lower = new ChartBuilder().WithSongName("Napalm").WithType(ChartType.Double).WithLevel(22).Build();
        RecapPlayerBuilder Playing(int hardest) => Somebody().Passed(onPhoenix, mix: MixEnum.Phoenix)
            .Passed(lower, mix: MixEnum.Phoenix).Played(AMadeUpYear.Plays(50, _ => lower with { Level = hardest }).InSessionsOf(50))
            .Passed(lower with { Level = hardest });
        var gone = new ChartBuilder().WithSongName("Gone").WithType(ChartType.Double).WithLevel(24).Build();

        Assert.Equal((22, 23), WhatHappenedTo(Playing(23), KindOfYear2026.TheBreakthrough) is WhatHappened.TheBreakthrough higher
            ? (higher.Before, higher.Now)
            : default);
        Assert.IsNotType<WhatHappened.TheBreakthrough>(
            WhatHappenedTo(Playing(23).Passed(gone, mix: MixEnum.Phoenix), KindOfYear2026.TheBreakthrough));
        Assert.IsNotType<WhatHappened.TheBreakthrough>(WhatHappenedTo(Playing(22), KindOfYear2026.TheBreakthrough));
    }

    public static TheoryData<string, KindOfYear2026, bool> FirstsThatFit => new()
    {
        { "first seen in May", KindOfYear2026.TheDebut, false },
        { "first seen in May with 20 passes", KindOfYear2026.TheCameo, false },
        { "first seen in May with an XX score", KindOfYear2026.TheCameo, false },
        { "first seen in July with 20 passes", KindOfYear2026.TheDebut, false },
        { "here for years", KindOfYear2026.TheCameo, false }
    };

    [Theory]
    [Trait("Verifies", "Y26TYPE-014")]
    [MemberData(nameof(FirstsThatFit))]
    public void UnderFiftyPlaysTheFirstThatFitsIsTheirs(string who, KindOfYear2026 kind, bool wasHereBefore)
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(21, i => Songs[200 + i]).InSessionsOf(11));
        player = who switch
        {
            "first seen in May" => player.FirstSeen(InMay).Passed(Songs.Take(19), mix: MixEnum.Phoenix),
            "first seen in May with 20 passes" => player.FirstSeen(InMay).Passed(Songs.Take(20), mix: MixEnum.Phoenix),
            "first seen in May with an XX score" => player.FirstSeen(InMay).WithAScoreOn(MixEnum.XX, Conflict),
            "first seen in July with 20 passes" => player.FirstSeen(InJuly).Passed(Songs.Take(20), mix: MixEnum.Phoenix),
            _ => player.FirstSeen(YearsAgo).Passed(Songs.Take(20), mix: MixEnum.Phoenix)
        };

        var what = WhatHappenedTo(player);

        Assert.Equal((kind, wasHereBefore), (what.Kind, what is WhatHappened.TheDebut { WasHereBefore: true }));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-014")]
    public void WhoeverIsLeftReallyGotGoingThisYear()
    {
        var busier = Enumerable.Range(0, 9).Select(_ => PlayingOn(Enumerable.Range(0, 30), 2).Build()).ToArray();

        var debut = Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(PlayingOn([0, 1, 2], 20, _ => Conflict), busier));

        Assert.True(debut.WasHereBefore);
        Assert.Equal(new FirstPlay(Conflict.Id, new DateOnly(2026, 7, 9)), debut.FirstPlay);
    }

    [Theory]
    [Trait("Verifies", "Y26-004")]
    [InlineData("nothing", true)]
    [InlineData("Phoenix the day after", true)]
    [InlineData("Phoenix the day before, without a date", true)]
    [InlineData("Phoenix the day before", false)]
    [InlineData("Phoenix the year before", false)]
    [InlineData("Rise the day before", false)]
    [InlineData("Rise Arcade the day before", false)]
    public void TheirFirstSongIsToldWhenNoDatedPlayOnAnotherMixCameBefore(string elsewhere, bool isTold)
    {
        RecapPlayer player = new RecapPlayerBuilder().FirstSeen(InJuly).Played(Conflict, InJuly);
        RecapPlayer With(DateTimeOffset at, MixEnum mix = MixEnum.Phoenix, bool hasADate = true) => new RecapPlayerBuilder()
            .FirstSeen(InJuly).Played(Conflict, InJuly).Played(Songs[0], at, hasADate, mix: mix);
        player = elsewhere switch
        {
            "Phoenix the day after" => With(InJuly.AddDays(1)),
            "Phoenix the day before, without a date" => With(InJuly.AddDays(-1), hasADate: false),
            "Phoenix the day before" => With(InJuly.AddDays(-1)),
            "Rise the day before" => With(InJuly.AddDays(-1), MixEnum.Rise),
            "Rise Arcade the day before" => With(InJuly.AddDays(-1), MixEnum.RiseArcade),
            "Phoenix the year before" => player with
            {
                LastDatedPhoenixPlayBefore = new PlayBuilder().By(player.Id).Playing(MixEnum.Phoenix).On(Conflict.Id).At(YearsAgo)
            },
            _ => player
        };

        Assert.Equal(isTold ? new FirstPlay(Conflict.Id, new DateOnly(2026, 7, 9)) : null,
            Assert.IsType<WhatHappened.TheDebut>(WhatHappenedTo(player)).FirstPlay);
    }

    private static RecapPlayerBuilder OnPhoenixAlone(int newCharts, int beaten = 0, int again = 0, int daysAfterJuly9 = -100,
        int beatenWithoutTheOldScore = 0)
    {
        return Somebody().RatedOnPhoenixBefore(new DateOnly(2025, 12, 20), 17, 17, newCharts).PassedOnPhoenixBefore(Songs.Take(100))
            .Passed(Songs.Take(newCharts + beatenWithoutTheOldScore + 100), 960_000, MixEnum.Phoenix)
            .Played(Enumerable.Range(0, beaten + again + beatenWithoutTheOldScore + newCharts).Select(i => new RecapPlayBuilder()
                .On(Songs[i < beaten + again ? i : 100 + i - beaten - again]).Scoring(i < beaten ? 960_000 : 940_000)
                .WithoutADate().At(InJuly.AddDays(daysAfterJuly9)).Build()), MixEnum.Phoenix);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(13, 20, 0, KindOfYear2026.TheUpgrade)]
    [InlineData(14, 20, 0, KindOfYear2026.TheLastDance)]
    [InlineData(0, 19, 20, KindOfYear2026.TheLastDance)]
    [InlineData(20, 13, 0, KindOfYear2026.NewGround)]
    [InlineData(20, 14, 0, KindOfYear2026.TheLastDance)]
    [InlineData(19, 0, 0, KindOfYear2026.TheLastDance)]
    public void OnPhoenixAloneTwentyBeatenScoresOrNewChartsTellTheYear(int newCharts, int beaten, int again, KindOfYear2026 kind)
    {
        Assert.Equal(kind, KindOf(OnPhoenixAlone(newCharts, beaten, again)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public void OnPhoenixAloneItTellsTheScoresTheyBeatAndHowManyChartsTheyScored()
    {
        Assert.Equal(new WhatHappened.TheUpgradeOnPhoenix(24, 40), WhatHappenedTo(OnPhoenixAlone(10, 24, 6)));
        Assert.Equal(new WhatHappened.NewGroundOnPhoenix(30, 40), WhatHappenedTo(OnPhoenixAlone(30, 10)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(30, 20, KindOfYear2026.NewGround)]
    [InlineData(30, 21, KindOfYear2026.TheLastDance)]
    [InlineData(13, 20, KindOfYear2026.TheUpgrade)]
    [InlineData(14, 20, KindOfYear2026.TheLastDance)]
    [InlineData(12, 19, KindOfYear2026.TheLastDance)]
    public void OnlyAsManyChartsAreNewAsThePassCountGrewByAndTheRestAreOldScoresBeaten(int newCharts, int others, KindOfYear2026 kind)
    {
        Assert.Equal(kind, KindOf(OnPhoenixAlone(newCharts, beatenWithoutTheOldScore: others)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public void TheNumbersOfAYearOnPhoenixAloneGoByThePassCountToo()
    {
        var before = new DateOnly(2025, 12, 20);

        Assert.Equal(new WhatHappened.NewGroundOnPhoenix(30, 50), WhatHappenedTo(OnPhoenixAlone(30, beatenWithoutTheOldScore: 20)));
        Assert.Equal(new WhatHappened.TheUpgradeOnPhoenix(24, 40), WhatHappenedTo(OnPhoenixAlone(10, 4, 6, beatenWithoutTheOldScore: 20)));
        Assert.Equal(new WhatHappened.TheUpgradeOnPhoenix(30, 35), WhatHappenedTo(OnPhoenixAlone(30, again: 5).RatedOnPhoenixBefore(before, 17)));
        Assert.Equal(new WhatHappened.NewGroundOnPhoenix(30, 35),
            WhatHappenedTo(OnPhoenixAlone(30, again: 5).RatedOnPhoenixBefore(before, 17, 17, 36)));
    }

    [Theory]
    [Trait("Verifies", "Y26-004")]
    [InlineData(1, 31)]
    [InlineData(0, null)]
    public void HowManyChartsTheyScoredIsLeftOutWhenThatNumberIsToldAlready(int others, int? told)
    {
        RecapPlayerBuilder LastSeenInMarch(int passes) => Somebody().RatedOnPhoenixBefore(new DateOnly(2025, 12, 20), 17, 17)
            .PassedOnPhoenixBefore(Songs.Take(30 + others)).Passed(Songs.Take(30 + others), mix: MixEnum.Phoenix)
            .Played(AMadeUpYear.Plays(passes, i => Songs[i]).InSessionsOf(50, InJuly.AddDays(-100)), MixEnum.Phoenix);
        var stayed = LastSeenInMarch(others).Played(AMadeUpYear.Plays(30, i => Songs[others + i]).InSessionsOf(15, InJuly), MixEnum.Phoenix);

        Assert.Equal(new WhatHappened.NewGroundOnPhoenix(30, told), WhatHappenedTo(OnPhoenixAlone(30, others)));
        Assert.Equal(new WhatHappened.TheUpgradeOnPhoenix(30, told), WhatHappenedTo(OnPhoenixAlone(others, 30)));
        Assert.Equal((30 + others, 30, told == null), WhatHappenedTo(LastSeenInMarch(30)) is WhatHappened.TheLastDance last
            ? (last.PassedCharts, last.ScoredCharts ?? 30, last.ScoredCharts == null)
            : default);
        Assert.Equal((30, told), WhatHappenedTo(stayed) is WhatHappened.TheHoldout holdout ? (holdout.Since!.Plays, holdout.ScoredCharts) : default);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(2025, 9, 30)]
    [InlineData(2024, 11, 2)]
    public void WithoutARatingFromTheAutumnBeforeNobodyCanTellOldScoresFromNew(int year, int month, int day)
    {
        var collection = OnPhoenixAlone(150).RatedOnPhoenixBefore(new DateOnly(year, month, day), 14, 17).Build();

        Assert.Equal(new WhatHappened.TheLastDance(new DateOnly(2026, 3, 31), 250, null, 1), WhatHappenedTo(collection));
        Assert.Equal(new WhatHappened.TheLastDance(new DateOnly(2026, 3, 31), 250, null, 1),
            WhatHappenedTo(collection with { PhoenixRatings = RatedOnPhoenix.Never }));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(1, KindOfYear2026.TheClimb)]
    [InlineData(.9, KindOfYear2026.TheLastDance)]
    public void OnPhoenixAloneAWholeCompetitiveLevelIsAClimb(double gained, KindOfYear2026 kind)
    {
        var what = WhatHappenedTo(OnPhoenixAlone(5).RatedOnPhoenixBefore(new DateOnly(2025, 10, 1), 17, 17 + gained));

        Assert.Equal(kind, what.Kind);
        if (what is WhatHappened.TheClimbOnPhoenix climb) Assert.Equal((17, 18), (climb.From, climb.To));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public void OnPhoenixAloneAHarderPassThanAnyBeforeIsABreakthrough()
    {
        var napalm = new ChartBuilder().WithSongName("Napalm").WithType(ChartType.Double).WithLevel(23).Build();
        var skybound = napalm with { Id = Guid.NewGuid(), Level = 20 };
        RecapPlayerBuilder PassingConflict() => OnPhoenixAlone(0).Passed(Conflict, mix: MixEnum.Phoenix)
            .Played(Conflict, InMay, mix: MixEnum.Phoenix);

        Assert.Equal(new WhatHappened.TheBreakthroughOnPhoenix(ChartType.Single, 17, 21, null), WhatHappenedTo(PassingConflict()));
        Assert.Equal(new WhatHappened.TheBreakthroughOnPhoenix(ChartType.Single, 17, 21, null)
                { FirstChartWhenNotTheirHardestOfAll = Conflict.Id },
            WhatHappenedTo(PassingConflict().Passed(napalm, mix: MixEnum.Phoenix).PassedOnPhoenixBefore([napalm])));
        Assert.Equal(new WhatHappened.TheBreakthroughOnPhoenix(ChartType.Double, 20, 23, null), WhatHappenedTo(PassingConflict()
            .Passed(skybound, mix: MixEnum.Phoenix).PassedOnPhoenixBefore([skybound]).Passed(napalm, mix: MixEnum.Phoenix)
            .Played(napalm, InMay, mix: MixEnum.Phoenix)));
    }

    private static RecapPlayerBuilder StayingOnPhoenix(int plays, int days)
    {
        return Somebody().Passed(Songs.Take(20), mix: MixEnum.Phoenix)
            .Played(AMadeUpYear.Plays(plays, i => Songs[i]).InSessionsOf((plays + days - 1) / days, InJuly), MixEnum.Phoenix);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public void WhoeverPlaysPhoenixOnAfterPhoenix2CameOutIsAHoldout()
    {
        var holdout = Assert.IsType<WhatHappened.TheHoldout>(WhatHappenedTo(StayingOnPhoenix(12, 3)));
        Assert.Equal(new PlaysSince(12, 3), holdout.Since);
        Assert.Equal(3, holdout.DaysOnPhoenix.Count);

        Assert.Equal(KindOfYear2026.TheHoldout, KindOf(StayingOnPhoenix(5, 1)));
        Assert.Equal(new WhatHappened.TheLastDance(new DateOnly(2026, 7, 9), 20, null, 1), WhatHappenedTo(StayingOnPhoenix(4, 1)));
        Assert.Equal(KindOfYear2026.TheDebut, KindOf(StayingOnPhoenix(5, 1).FirstSeen(InMay)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(14, KindOfYear2026.TheHoldout)]
    [InlineData(13, KindOfYear2026.TheLastDance)]
    public void SomebodyLastSeenOnPhoenixTwoWeeksAfterItIsAHoldoutToo(int daysAfter, KindOfYear2026 kind)
    {
        var player = Somebody().Passed(Songs.Take(20), mix: MixEnum.Phoenix)
            .Played(Songs[0], InJuly.AddDays(daysAfter), false, mix: MixEnum.Phoenix);

        Assert.Equal(kind, KindOf(player));
        Assert.Equal(kind, WhatHappenedTo(player, KindOfYear2026.TheLastDance).Kind);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(1, KindOfYear2026.TheDebut)]
    [InlineData(2, KindOfYear2026.TheHoldout)]
    public void TheDaysOfAHoldoutAreThePlayersOwn(int evenings, KindOfYear2026 kind)
    {
        var what = WhatHappenedTo(Somebody().FirstSeen(InMay).Played(EveningsOverMidnightInUtc(evenings, 10), MixEnum.Phoenix));

        Assert.Equal(kind, what.Kind);
        if (what is WhatHappened.TheHoldout holdout) Assert.Equal((new PlaysSince(20, 2), 2), (holdout.Since, holdout.DaysOnPhoenix.Count));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData(23, KindOfYear2026.TheHoldout, 23)]
    [InlineData(-1, KindOfYear2026.TheLastDance, 22)]
    [InlineData(1, KindOfYear2026.TheLastDance, 22)]
    public void TheDayTheyWereLastSeenOnPhoenixIsThePlayersOwnToo(int hours, KindOfYear2026 kind, int day)
    {
        var last = new DateTimeOffset(2026, 7, 23, 0, 0, 0, TimeSpan.Zero).AddHours(hours);

        var what = WhatHappenedTo(Somebody().Played(EveningsOverMidnightInUtc(2, 10, 3), MixEnum.Phoenix).Played(Conflict, last, mix: MixEnum.Phoenix));

        Assert.Equal(kind, what.Kind);
        Assert.Equal(new DateOnly(2026, 7, day), what is WhatHappened.TheLastDance dance ? dance.LastSeen : ((WhatHappened.TheHoldout)what).DaysOnPhoenix[^1]);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-018")]
    [InlineData(4, KindOfYear2026.TheLastDance)]
    [InlineData(5, KindOfYear2026.TheHoldout)]
    public void ALastDanceGivesWayToWhateverElseFits(int plays, KindOfYear2026 kind)
    {
        Assert.Equal(kind, WhatHappenedTo(StayingOnPhoenix(plays, 1), KindOfYear2026.TheLastDance).Kind);
        Assert.Equal(KindOfYear2026.TheDebut, WhatHappenedTo(StayingOnPhoenix(plays, 1).FirstSeen(InMay), KindOfYear2026.TheLastDance).Kind);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-018")]
    public void AKindOfYearStaysWhileItIsTrueAndGivesWayWhenItIsNotOrToACrossover()
    {
        var fails = AMadeUpYear.Plays(8, _ => Conflict).Select(play => play.Failed()).InSessionsOf(8, InJuly);
        RecapPlayerBuilder Both() => Passing(50, 30).Played(fails);

        Assert.Equal(KindOfYear2026.TheRebuild, WhatHappenedTo(Both()).Kind);
        Assert.Equal(KindOfYear2026.TheGrudgeMatch, WhatHappenedTo(Both(), KindOfYear2026.TheGrudgeMatch).Kind);
        Assert.Equal(KindOfYear2026.TheRebuild, WhatHappenedTo(Passing(50, 30), KindOfYear2026.TheGrudgeMatch).Kind);
        Assert.Equal(KindOfYear2026.TheCrossover, WhatHappenedTo(Both().Passed(AMadeUpYear.Charts(120, 12), mix: MixEnum.Rise),
            KindOfYear2026.TheGrudgeMatch).Kind);
    }
}
