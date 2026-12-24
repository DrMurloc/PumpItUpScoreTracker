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

public sealed class WhatTheyPickTests
{
    private static readonly DateTimeOffset HardmodeOpened = new(2026, 9, 15, 13, 0, 0, TimeSpan.Zero);

    private readonly Chart _coOp = AMadeUpYear.Charts(1, 2, ChartType.CoOp)[0];
    private readonly Chart _double = AMadeUpYear.Charts(1, 18, ChartType.Double)[0];
    private readonly Chart _single = AMadeUpYear.Charts(1, 17)[0];

    private RecapPlayer Playing(int plays, params (Chart Chart, int Plays)[] charts)
    {
        var picks = charts.SelectMany(chart => Enumerable.Repeat(chart.Chart, chart.Plays)).ToArray();
        return new RecapPlayerBuilder().Played(
            AMadeUpYear.Plays(plays, i => i < picks.Length ? picks[i] : _single).InSessionsOf(20));
    }

    private static Chart Song(string name, MixEnum from = MixEnum.Phoenix, SongType type = SongType.Arcade,
        Channel? channel = null, ChartType chartType = ChartType.Single, int level = 17)
    {
        var chart = new ChartBuilder().WithSongName(name).WithOriginalMix(from).WithSongType(type)
            .WithType(chartType).WithLevel(level);
        return channel == null ? chart : chart.WithChannel(channel.Value);
    }

    public static TheoryData<Badge2026, int, string> SharesOfDatedPlays()
    {
        return new TheoryData<Badge2026, int, string>
        {
            { Badge2026.NewSongSmell, 50, "new" }, { Badge2026.BanYaRaisedYouRight, 12, "old" },
            { Badge2026.WillDanceForTitles, 10, "title" }, { Badge2026.WillDanceForTitles, 10, "boss" },
            { Badge2026.MainDancer, 20, "k-pop" }, { Badge2026.PlacesToBe, 7, "short cut" },
            { Badge2026.AreWeThereYet, 5, "full song" }, { Badge2026.AreWeThereYet, 5, "remix" }
        };
    }

    private static Chart ChartOf(string kind)
    {
        return kind switch
        {
            "new" => Song("Brand New", MixEnum.Phoenix2),
            "old" => Song("Hypnosis", MixEnum.NxAbsolute),
            "title" => Song("Love is a Danger Zone", chartType: ChartType.Double, level: 21),
            "boss" => Song("Slam", level: 18),
            "k-pop" => Song("Nxde", channel: Channel.KPop),
            "short cut" => Song("Overblow - SHORT CUT -", type: SongType.ShortCut),
            "full song" => Song("Gargoyle - FULL SONG -", type: SongType.FullSong),
            _ => Song("Vacuum Cleaner", type: SongType.Remix)
        };
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-016")]
    [Trait("Verifies", "Y26BADGE-001")]
    [MemberData(nameof(SharesOfDatedPlays))]
    public void AShareOfDatedPlaysIsEarnedAtItsBarAndNotOnePlayUnderIt(Badge2026 badge, int bar, string kind)
    {
        var chart = ChartOf(kind);

        Assert.Equal(new MeasuredBadge(bar / 100.0, true), badge.Measured(Playing(100, (chart, bar))));
        Assert.Equal(new MeasuredBadge((bar - 1) / 100.0, false), badge.Measured(Playing(100, (chart, bar - 1))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void ExactlyAtTheBarIsEnoughAndOnePlayShortOfTheMinimumIsNoMeasure()
    {
        var chart = Song("Brand New", MixEnum.Phoenix2);

        Assert.True(Badge2026.NewSongSmell.IsHeldBy(Playing(50, (chart, 25))));
        Assert.Null(Badge2026.NewSongSmell.Measured(Playing(49, (chart, 49))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void CoOpsFailsAndStoppedRunsAreDatedPlaysAndAScoreWithoutADateIsNot()
    {
        var charts = new[] { Song("Brand New", MixEnum.Phoenix2), _coOp };
        var plays = AMadeUpYear.Plays(50, i => charts[i % 2]).Select((play, i) => (i % 5) switch
        {
            1 => play.Failed(),
            2 => play.Stopped(),
            3 => play.WalkedOff(),
            _ => play
        }).InSessionsOf(25);
        var typed = AMadeUpYear.Plays(50, _ => _single).Select(play => play.WithoutADate()).InSessionsOf(50);

        Assert.Equal(new MeasuredBadge(.5, true),
            Badge2026.NewSongSmell.Measured(new RecapPlayerBuilder().Played(plays).Played(typed)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-016")]
    [InlineData(MixEnum.Phoenix2, true, false)]
    [InlineData(MixEnum.Rise, false, false)]
    [InlineData(MixEnum.RiseArcade, false, false)]
    [InlineData(MixEnum.Fiesta, false, false)]
    [InlineData(MixEnum.Pro2, false, true)]
    [InlineData(MixEnum.FirstDanceFloor, false, true)]
    public void ASongIsAsOldAsItsOldestChartOnPhoenix2(MixEnum oldest, bool isNew, bool isFromBeforeFiesta)
    {
        var played = Song("Moonlight", MixEnum.Phoenix2);
        var everybody = new EverybodyBuilder().WithCharts(Song("Moonlight", oldest, chartType: ChartType.Double));

        Assert.Equal(isNew, Badge2026.NewSongSmell.Measured(Playing(60, (played, 60)), everybody)!.Value.IsEarned);
        Assert.Equal(isFromBeforeFiesta, Badge2026.BanYaRaisedYouRight.Measured(Playing(60, (played, 60)),
            new EverybodyBuilder().WithCharts(Song("Moonlight", oldest)))!.Value.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-016")]
    public void AShortCutIsASongOfItsOwnSoItCanBeNewWhenItsSongIsOld()
    {
        var cut = Song("Moonlight - SHORT CUT -", MixEnum.Phoenix2, SongType.ShortCut);
        var everybody = new EverybodyBuilder().WithCharts(Song("Moonlight", MixEnum.Nx));

        Assert.True(Badge2026.NewSongSmell.Measured(Playing(60, (cut, 60)), everybody)!.Value.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-016")]
    public void OnlyTheVeryChartATitleNamesCarriesIt()
    {
        var otherLevel = Song("Love is a Danger Zone", chartType: ChartType.Double, level: 22);
        var otherType = Song("Love is a Danger Zone", level: 21);

        Assert.Equal(0, Badge2026.WillDanceForTitles.Measured(
            Playing(60, (otherLevel, 30), (otherType, 30)))!.Value.Value);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-016")]
    [InlineData(5, .95, true, false)]
    [InlineData(6, .94, false, false)]
    [InlineData(79, .21, false, false)]
    [InlineData(80, .2, false, true)]
    public void AlmostOnlySinglesOrMostlyDoubles(int doubles, double singles, bool isAllSingles, bool isMostlyDoubles)
    {
        var walkedOff = AMadeUpYear.Plays(40, _ => _double).Select(play => play.WalkedOff())
            .InSessionsOf(40, AMadeUpYear.AMondayEvening.AddDays(30));
        var player = new RecapPlayerBuilder().Played(walkedOff).Played(
            Playing(120, (_double, doubles), (_coOp, 20)).Scores.Mixes[MixEnum.Phoenix2].Plays).Build();

        Assert.Equal(new MeasuredBadge(singles, isAllSingles), Badge2026.WhatsTheOtherPadFor.Measured(player));
        Assert.Equal(new MeasuredBadge(doubles / 100.0, isMostlyDoubles),
            Badge2026.IPaidForTheWholeStage.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-016")]
    public void APlayerWithoutDatesHasTheBadgesThatNeedNone()
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(540, i => i < 530 ? _single : _double)
            .Select(play => play.WithoutADate()).InSessionsOf(540)).Build();

        Assert.True(Badge2026.WhatsTheOtherPadFor.IsHeldBy(player));
        Assert.All(SharesOfDatedPlays().Select(share => (Badge2026)share[0]), badge => Assert.Null(badge.Measured(player)));
        Assert.Null(Badge2026.WhatsTheOtherPadFor.Measured(Playing(60, (_coOp, 11))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-016")]
    [InlineData(8, 3, true)]
    [InlineData(7, 3, false)]
    [InlineData(8, 2, false)]
    public void WhosGotPlayer2IsEightCoOpsInAHundredPlaysOverThreeSessions(int coOps, int sessions, bool isEarned)
    {
        var plays = AMadeUpYear.Plays(100, i => i % 20 < 4 && i / 20 < sessions && i / 20 + i % 20 * sessions < coOps
            ? _coOp : _single).InSessionsOf(20);

        Assert.Equal(new MeasuredBadge(coOps / 100.0, isEarned),
            Badge2026.WhosGotPlayer2.Measured(new RecapPlayerBuilder().Played(plays)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-016")]
    public void ACoOpWithoutADateCountsTheDayItWasSavedAsItsSession()
    {
        RecapPlayer Typing(params int[] days)
        {
            return new RecapPlayerBuilder().Played(days.Select(day => new RecapPlayBuilder().On(_coOp).WithoutADate()
                .At(AMadeUpYear.AMondayEvening.AddDays(day)).Build())).Played(
                Playing(52, (_coOp, 1)).Scores.Mixes[MixEnum.Phoenix2].Plays);
        }

        Assert.True(Badge2026.WhosGotPlayer2.IsHeldBy(Typing(40, 40, 40, 41)));
        Assert.False(Badge2026.WhosGotPlayer2.IsHeldBy(Typing(40, 40, 40, 40)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-017")]
    [InlineData(new[] { 16, 16, 16, 16, 16, 20 }, 20 / 30.0, true)]
    [InlineData(new[] { 16, 16, 16, 16, 17, 17, 17, 18, 19 }, 18 / 72.0, true)]
    [InlineData(new[] { 16, 16, 16, 16, 17, 17, 18, 18, 19 }, 16 / 72.0, false)]
    public void OneFolderAtATimeIsHowOftenTwoChartsOfASessionShareAFolder(int[] levels, double often, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(often, isEarned),
            Badge2026.OneFolderAtATime.Measured(EverySession(9, Levels(levels))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-017")]
    [InlineData(new[] { 14, 16, 18, 20 }, 20 / 6.0, true)]
    [InlineData(new[] { 13, 14, 16, 16, 17, 20 }, 44 / 15.0, true)]
    [InlineData(new[] { 13, 15, 15, 17, 17, 20 }, 43 / 15.0, false)]
    public void TheWholeBuffetIsHowFarApartTwoChartsOfASessionAre(int[] levels, double apart, bool isEarned)
    {
        var measured = Badge2026.TheWholeBuffet.Measured(EverySession(13, Levels(levels)))!.Value;

        Assert.Equal(apart, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-017")]
    public void ASingleIsNeverSetBesideADouble()
    {
        var charts = Levels(new[] { 10, 11, 12, 13 }).Concat(Levels(new[] { 20, 21, 22, 23 }, ChartType.Double)).ToArray();

        Assert.Equal(10 / 6.0, Badge2026.TheWholeBuffet.Measured(EverySession(7, charts))!.Value.Value, 9);
        Assert.Equal(0, Badge2026.OneFolderAtATime.Measured(EverySession(9,
            Levels(new[] { 10, 11, 12 }).Concat(Levels(new[] { 10, 11, 12 }, ChartType.Double)).ToArray()))!.Value.Value);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-017")]
    public void ABiggerSessionWeighsMoreAndAChartCountsOnceASession()
    {
        var small = Levels(new[] { 16, 16, 16, 16, 16, 16 });
        var big = Levels(Enumerable.Range(5, 18).ToArray());
        var sessions = new[] { small, small.Concat(small).ToArray(), big };
        var plays = sessions.SelectMany((charts, day) => charts.Select(chart => new RecapPlayBuilder().On(chart))
            .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(day)));
        var typed = AMadeUpYear.Plays(20, _ => _single).Select(play => play.WithoutADate()).InSessionsOf(20);

        Assert.Equal((6 * 1 + 6 * 1 + 18 * 0) / 30.0, Badge2026.OneFolderAtATime.Measured(
            new RecapPlayerBuilder().Played(plays).Played(typed))!.Value.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-017")]
    public void BothTakeThreeBigEnoughSessionsAndFiftyPlaysWithCoOpsAndWalkOffsLeftOut()
    {
        var charts = Levels(new[] { 14, 16, 18, 20, 22, 24 });
        RecapPlayer With(Chart[] session, int sessions, int filler) => new RecapPlayerBuilder()
            .Played(EverySession(sessions, session).Scores.Mixes[MixEnum.Phoenix2].Plays)
            .Played(AMadeUpYear.Plays(filler, _ => _coOp).InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(60)));
        var walkedOff = new RecapPlayerBuilder().Played(Enumerable.Range(0, 9).SelectMany(day => charts.Select((chart, i) =>
        {
            var play = new RecapPlayBuilder().On(chart);
            return i < 3 ? play.WalkedOff() : play;
        }).InSessionsOf(6, AMadeUpYear.AMondayEvening.AddDays(day)))).Build();

        foreach (var badge in new[] { Badge2026.OneFolderAtATime, Badge2026.TheWholeBuffet })
        {
            Assert.NotNull(badge.Measured(With(charts, 3, 32)));
            Assert.Null(badge.Measured(With(charts, 3, 31)));
            Assert.Null(badge.Measured(With(charts, 2, 40)));
            Assert.Null(badge.Measured(walkedOff));
        }

        Assert.Null(Badge2026.OneFolderAtATime.Measured(With(charts.Take(5).ToArray(), 12, 0)));
        Assert.Null(Badge2026.TheWholeBuffet.Measured(With(charts.Take(3).ToArray(), 20, 0)));
    }

    private static Chart[] Levels(IReadOnlyList<int> levels, ChartType type = ChartType.Single)
    {
        return levels.Select((level, i) => Song($"Song {i}", chartType: type, level: level)).ToArray();
    }

    private static RecapPlayer EverySession(int sessions, Chart[] charts)
    {
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(sessions * charts.Length, i => charts[i % charts.Length])
            .InSessionsOf(charts.Length));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-018")]
    [InlineData(95, true, false)]
    [InlineData(94, false, false)]
    [InlineData(51, false, false)]
    [InlineData(50, false, true)]
    public void OnceTheyHoldFiftyEveryPlayEitherCouldHaveRaisedPumbilityOrNot(int could, bool isEarned, bool isTheOther)
    {
        var player = Holding(50, 950_000).Played(AMadeUpYear.Plays(100, i => i < could ? _double : _coOp)
            .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(9)));

        Assert.Equal(new MeasuredBadge(could / 100.0, isEarned), Badge2026.ButDoesItCount.Measured(player));
        Assert.Equal(new MeasuredBadge((100 - could) / 100.0, isTheOther),
            Badge2026.PumbilityNeverHeardOfHer.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-018")]
    public void TheSameWorthIsNotMoreAndNoPlateCountsAsARoughGame()
    {
        var sameWorth = AMadeUpYear.Charts(50, 19);
        RecapPlayerBuilder Then(RecapPlayerBuilder player) => player.Played(
            AMadeUpYear.Plays(50, i => sameWorth[i]).Select(play => play.Failed())
                .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(9)));

        Assert.Equal(0, Badge2026.ButDoesItCount.Measured(
            Then(Holding(50, 1_000_000, PhoenixPlate.PerfectGame)))!.Value.Value);
        Assert.Equal(1, Badge2026.ButDoesItCount.Measured(Then(Holding(50, 1_000_000)))!.Value.Value);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-018")]
    [InlineData(50, 50, true)]
    [InlineData(50, 49, false)]
    [InlineData(49, 80, false)]
    public void ItStartsWithFiftyPassesFromLevelTenUpAndTakesFiftyPlaysFromThen(int held, int after, bool isMeasured)
    {
        var charts = AMadeUpYear.Charts(held, 20, ChartType.Double);
        var betterAtOnce = new RecapPlayBuilder().On(charts[0]).Scoring(960_000)
            .At(AMadeUpYear.AMondayEvening.AddMinutes(2)).Build();
        var player = Holding(charts, 950_000).Played(new[] { betterAtOnce })
            .Played(AMadeUpYear.Charts(30, 9).Select(chart => new RecapPlayBuilder().On(chart))
                .InSessionsOf(30, AMadeUpYear.AMondayEvening.AddDays(-9)))
            .Played(AMadeUpYear.Plays(after, _ => _double).Select(play => play.Failed())
                .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(9)))
            .Played(AMadeUpYear.Plays(10, _ => _double).Select(play => play.WalkedOff())
                .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(20)));

        Assert.Equal(isMeasured, Badge2026.ButDoesItCount.Measured(player) != null);
        Assert.Equal(isMeasured, Badge2026.PumbilityNeverHeardOfHer.Measured(player) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-018")]
    public void ABetterScoreOnAChartTheyHoldMovesTheirFiftiethBest()
    {
        var held = AMadeUpYear.Charts(50, 20, ChartType.Double);
        var raised = held.Select(chart => new RecapPlayBuilder().On(chart).Scoring(1_000_000)
            .WithPlate(PhoenixPlate.PerfectGame)).InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(9));
        var then = AMadeUpYear.Plays(50, _ => _double).Select(play => play.Failed())
            .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(20));

        Assert.Equal(new MeasuredBadge(.5, false), Badge2026.ButDoesItCount.Measured(
            Holding(held, 900_000).Played(raised).Played(then)));
    }

    private static RecapPlayerBuilder Holding(int charts, int score, PhoenixPlate? plate = null)
    {
        return Holding(AMadeUpYear.Charts(charts, 20, ChartType.Double), score, plate);
    }

    private static RecapPlayerBuilder Holding(IEnumerable<Chart> charts, int score, PhoenixPlate? plate = null)
    {
        return new RecapPlayerBuilder().Played(charts.Select(chart =>
        {
            var pass = new RecapPlayBuilder().On(chart).Scoring(score);
            return plate == null ? pass : pass.WithPlate(plate.Value);
        }).InSessionsOf(50));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-019")]
    [InlineData(15, true)]
    [InlineData(14, false)]
    public void BeforeItWasCoolIsThreeEighthsFromTheHalfTheWorldPlaysLeast(int least, bool isEarned)
    {
        var folder = AMadeUpYear.Charts(80, 18);

        Assert.Equal(new MeasuredBadge(least / 40.0, isEarned), Badge2026.BeforeItWasCool.Measured(
            Trying(folder.Take(40 - least).Concat(folder.Skip(80 - least))),
            new EverybodyBuilder().WithTheMostPlayedFirst(folder)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-019")]
    public void TheMiddleOfAnOddFolderIsPlayedLessAndAChartWithoutAPlaceIsPopular()
    {
        var odd = AMadeUpYear.Charts(31, 18);
        var withoutAPlace = AMadeUpYear.Charts(1, 19);
        var ofANewSong = Song("Brand New", MixEnum.Phoenix2, level: 18);

        Assert.Equal(16 / 32.0, Badge2026.BeforeItWasCool.Measured(Trying(odd.Concat(withoutAPlace).Append(ofANewSong)),
            new EverybodyBuilder().WithTheMostPlayedFirst(odd.Append(ofANewSong)))!.Value.Value);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-019")]
    public void WhoHoldsEasyModeIsRightThereDoesNotAlsoHoldBeforeItWasCool()
    {
        var folder = AMadeUpYear.Charts(80, 18);
        var player = Trying(folder.Skip(40).Take(40)).ShowingHardmode();
        var everybody = new EverybodyBuilder().WithTheMostPlayedFirst(folder);

        Assert.Equal(new MeasuredBadge(1, true), Badge2026.BeforeItWasCool.Measured(player, everybody));
        Assert.Equal(new MeasuredBadge(1, false), Badge2026.BeforeItWasCool.Measured(player,
            new EverybodyBuilder().WithTheMostPlayedFirst(folder).WithHardmodeCharts(folder.Skip(40).Take(4))));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-019")]
    [Trait("Verifies", "HARDMODE-015")]
    [InlineData(4, true, true)]
    [InlineData(3, true, false)]
    [InlineData(4, false, false)]
    public void EasyModeIsRightThereIsATenthHardmodeChartsWithTheSwitchOn(int hardmode, bool isSwitchedOn, bool isEarned)
    {
        var charts = AMadeUpYear.Charts(40, 18);
        var player = isSwitchedOn ? Trying(charts).ShowingHardmode() : Trying(charts);

        Assert.Equal(new MeasuredBadge(hardmode / 40.0, isEarned), Badge2026.EasyModeIsRightThere.Measured(player,
            new EverybodyBuilder().WithHardmodeCharts(charts.Take(hardmode))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-019")]
    public void OnlyChartsFromLevelFourteenUpSinceHardmodeOpenedCountDatedOrNot()
    {
        var charts = AMadeUpYear.Charts(30, 14);
        var filler = AMadeUpYear.Plays(30, _ => _coOp).InSessionsOf(30, HardmodeOpened.AddDays(9));
        RecapPlayer Trying(DateTimeOffset from, IEnumerable<Chart> tried, Func<RecapPlayBuilder, RecapPlayBuilder> how)
        {
            return new RecapPlayerBuilder().Played(filler).Played(tried.Select(chart =>
                how(new RecapPlayBuilder().On(chart)).At(from).Build()));
        }

        Assert.NotNull(Badge2026.EasyModeIsRightThere.Measured(Trying(HardmodeOpened, charts, play => play.WithoutADate())));
        Assert.Null(Badge2026.EasyModeIsRightThere.Measured(Trying(HardmodeOpened.AddSeconds(-1), charts, play => play)));
        Assert.Null(Badge2026.EasyModeIsRightThere.Measured(Trying(HardmodeOpened, charts, play => play.WalkedOff())));
        Assert.Null(Badge2026.EasyModeIsRightThere.Measured(Trying(HardmodeOpened, charts.Skip(1), play => play)));
        Assert.Null(Badge2026.EasyModeIsRightThere.Measured(
            Trying(HardmodeOpened, AMadeUpYear.Charts(30, 13), play => play)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-019")]
    public void ChartsOthersLeaveAloneTakeThirtyDifferentOnesWithADate()
    {
        var folder = AMadeUpYear.Charts(40, 18);

        Assert.NotNull(Badge2026.BeforeItWasCool.Measured(Trying(folder.Take(30))));
        Assert.Null(Badge2026.BeforeItWasCool.Measured(Trying(folder.Take(29))));
        Assert.Null(Badge2026.BeforeItWasCool.Measured(new RecapPlayerBuilder().Played(
            folder.Concat(folder).Select(chart => new RecapPlayBuilder().On(chart).WithoutADate()).InSessionsOf(80))));
    }

    private static RecapPlayerBuilder Trying(IEnumerable<Chart> charts)
    {
        var tried = charts.ToArray();
        return new RecapPlayerBuilder().Played(tried.Concat(tried).Select(chart =>
            new RecapPlayBuilder().On(chart).Failed()).InSessionsOf(tried.Length, HardmodeOpened.AddDays(2)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-020")]
    [InlineData(4, 8, 0, true)]
    [InlineData(4, 9, 0, false)]
    [InlineData(3, 3, 0, false)]
    [InlineData(1, 16, 5, true)]
    [InlineData(1, 16, 4, false)]
    [InlineData(7, 16, 0, false)]
    public void IsItMondayYetIsHalfOfTheirWeeksAndFourOrTheDailyStepOnFiveDays(int weeks, int allWeeks, int dailySteps,
        bool isEarned)
    {
        var firstWeek = new DateOnly(2026, 12, 14).AddDays(-7 * (allWeeks - 1));
        var everybody = WeeklyCharts(new DateOnly(2026, 12, 14));
        var player = new RecapPlayerBuilder()
            .Played(PlaysIn(firstWeek, 50, _single))
            .Played(Enumerable.Range(0, weeks).SelectMany(i => PlaysIn(firstWeek.AddDays(7 * i), 1, _double)))
            .OnTheDailyStep(Enumerable.Range(0, dailySteps).Select(i => firstWeek.AddDays(i)).ToArray());

        Assert.Equal(new MeasuredBadge(weeks / (double)allWeeks, isEarned),
            Badge2026.IsItMondayYet.Measured(player, everybody));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-020")]
    public void AWeekStartsOnMondayAtFiveUtcAndAWalkOffOrAnotherWeeksChartDoesNotCount()
    {
        var monday = new DateTimeOffset(2026, 12, 7, 5, 0, 0, TimeSpan.Zero);
        double WeeksOf(params RecapPlayBuilder[] plays)
        {
            return Badge2026.IsItMondayYet.Measured(new RecapPlayerBuilder()
                    .Played(PlaysIn(new DateOnly(2026, 11, 30), 50, _single)).Played(plays.Select(play => play.Build())),
                new EverybodyBuilder().WithAWeeklyChart(new DateOnly(2026, 12, 7), _double)
                    .WithAWeeklyChart(new DateOnly(2026, 12, 14), _coOp))!.Value.Value;
        }

        Assert.Equal(1 / 3.0, WeeksOf(new RecapPlayBuilder().On(_double).At(monday).Failed()));
        Assert.Equal(0, WeeksOf(new RecapPlayBuilder().On(_double).At(monday.AddSeconds(-1))));
        Assert.Equal(0, WeeksOf(new RecapPlayBuilder().On(_double).At(monday).WalkedOff()));
        Assert.Equal(0, WeeksOf(new RecapPlayBuilder().On(_double).At(monday.AddDays(7))));
        Assert.Equal(0, WeeksOf(new RecapPlayBuilder().On(_double).At(monday).WithoutADate()));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-020")]
    public void WeeksCountFromTheTwentiethOfJulyAndItTakesFiftyPlays()
    {
        var everybody = WeeklyCharts(new DateOnly(2026, 8, 10));
        RecapPlayer Playing(int plays) => new RecapPlayerBuilder()
            .Played(PlaysIn(new DateOnly(2026, 7, 13), plays - 4, _single))
            .Played(Enumerable.Range(0, 4).SelectMany(i => PlaysIn(new DateOnly(2026, 7, 20).AddDays(7 * i), 1, _double)));

        Assert.Equal(new MeasuredBadge(1, true), Badge2026.IsItMondayYet.Measured(Playing(50), everybody));
        Assert.Null(Badge2026.IsItMondayYet.Measured(Playing(49), WeeklyCharts(new DateOnly(2026, 8, 10))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-020")]
    public void TheDailyStepIsEnoughForAPlayerWithoutADatedPlay()
    {
        var typed = AMadeUpYear.Plays(50, _ => _single).Select(play => play.WithoutADate()).InSessionsOf(50);

        Assert.True(Badge2026.IsItMondayYet.IsHeldBy(new RecapPlayerBuilder().Played(typed)
            .OnTheDailyStep(Enumerable.Range(1, 5).Select(day => new DateOnly(2026, 9, day)).ToArray())));
        Assert.Null(Badge2026.IsItMondayYet.Measured(new RecapPlayerBuilder().Played(typed)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-020")]
    public void AWeekStartsToCountWhenItsWeeklyChartsAreThere()
    {
        var player = new RecapPlayerBuilder().Played(PlaysIn(new DateOnly(2026, 12, 14), 60, _double)).Build();

        Assert.Null(Badge2026.IsItMondayYet.Measured(player, WeeklyCharts(new DateOnly(2026, 12, 7))));
        Assert.Equal(new MeasuredBadge(1, false),
            Badge2026.IsItMondayYet.Measured(player, WeeklyCharts(new DateOnly(2026, 12, 14))));
        Assert.Equal(new MeasuredBadge(.5, false),
            Badge2026.IsItMondayYet.Measured(player, WeeklyCharts(new DateOnly(2026, 12, 21))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-020")]
    public void TheWeeksAndDailyStepsOfJanuaryDoNotCount()
    {
        var firstWeek = new DateOnly(2026, 11, 9);
        var player = new RecapPlayerBuilder().Played(PlaysIn(firstWeek, 50, _single))
            .Played(Enumerable.Range(0, 4).SelectMany(i => PlaysIn(firstWeek.AddDays(7 * i), 1, _double)))
            .OnTheDailyStep(Enumerable.Range(28, 4).Select(day => new DateOnly(2026, 12, day))
                .Append(new DateOnly(2027, 1, 1)).ToArray()).Build();

        Assert.Equal(new MeasuredBadge(4 / 8.0, true),
            Badge2026.IsItMondayYet.Measured(player, WeeklyCharts(new DateOnly(2027, 1, 25))));
        Assert.False(Badge2026.IsItMondayYet.IsHeldBy(player));
    }

    private EverybodyBuilder WeeklyCharts(DateOnly lastWeek)
    {
        return Enumerable.Range(0, 30).Aggregate(new EverybodyBuilder(),
            (everybody, i) => everybody.WithAWeeklyChart(lastWeek.AddDays(-7 * i), _double));
    }

    private static RecapPlay[] PlaysIn(DateOnly week, int count, Chart chart)
    {
        return AMadeUpYear.Plays(count, _ => chart)
            .InSessionsOf(count, new DateTimeOffset(week.AddDays(2), new TimeOnly(18, 0), TimeSpan.Zero));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-021")]
    [InlineData(151, true)]
    [InlineData(149, false)]
    public void FanClubPresidentIsFourTimesEverybodysShareOfOneArtist(int othersCharts, bool isEarned)
    {
        var measured = Badge2026.FanClubPresident.Measured(AFanOf("Doin"), Others(othersCharts))!.Value;

        Assert.Equal(15 / 50.0 / (15 / (50.0 + othersCharts)), measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-021")]
    [InlineData(15, 3, 5, true)]
    [InlineData(14, 3, 5, false)]
    [InlineData(15, 2, 5, false)]
    [InlineData(15, 3, 4, false)]
    public void AnArtistTakesFifteenPlaysThreeSongsAndFiveSessions(int plays, int songs, int sessions, bool isEarned)
    {
        var fan = AFanOf(Enumerable.Repeat("Doin", songs).ToArray(), sessions, 1, plays);

        Assert.Equal(isEarned, Badge2026.FanClubPresident.IsHeldBy(fan, Others(400)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-021")]
    public void ASongByTwoArtistsCountsForBothAndTheSpellingsOfANameAreOneArtist()
    {
        var fan = Badge2026.FanClubPresident.Measured(AFanOf("HyuN & MIIM", "INFX feat. Miori Celesta"), Others(400));

        Assert.Equal(15 / 50.0 / (15 / 450.0), fan!.Value.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-021")]
    public void AChartCountsOnceASessionAndPlayersUnderFiftyPlaysAreNotInThePile()
    {
        var tooFew = Playing(49, (new ChartBuilder().WithArtist("Doin").Build(), 49));

        Assert.Equal(Badge2026.FanClubPresident.Measured(AFanOf("Doin"), Others(400)),
            Badge2026.FanClubPresident.Measured(AFanOf("Doin", timesEach: 2), Others(400).Append(tooFew).ToArray()));
        Assert.Null(Badge2026.FanClubPresident.Measured(tooFew, Others(400)));
    }

    private static RecapPlayer[] Others(int charts)
    {
        var each = charts / 3;
        return new[] { each, each, charts - 2 * each }.Select(count => (RecapPlayer)new RecapPlayerBuilder().Played(
            AMadeUpYear.Charts(count, 16, song: "Other").Select(chart => new RecapPlayBuilder().On(chart))
                .InSessionsOf(count)).Played(AMadeUpYear.Plays(50, _ => AMadeUpYear.Charts(1, 16)[0])
                .Select(play => play.WithoutADate()).InSessionsOf(50))).ToArray();
    }

    private static RecapPlayer AFanOf(string artist, int timesEach = 1)
    {
        return AFanOf(Enumerable.Repeat(artist, 3).ToArray(), 5, timesEach);
    }

    private static RecapPlayer AFanOf(string artist, string other)
    {
        return AFanOf(new[] { artist, other, artist }, 5, 1);
    }

    private static RecapPlayer AFanOf(IReadOnlyList<string> artistsOfTheSongs, int sessions, int timesEach,
        int plays = 15)
    {
        var perSession = plays / sessions + (plays % sessions == 0 ? 0 : 1);
        var charts = Enumerable.Range(0, perSession).Select(i => new ChartBuilder()
            .WithSongName($"Fan {i % artistsOfTheSongs.Count}").WithLevel(10 + i)
            .WithArtist(artistsOfTheSongs[i % artistsOfTheSongs.Count]).Build()).ToArray();
        var fandom = Enumerable.Range(0, sessions).SelectMany(day => charts.Take(plays - day * perSession)
            .SelectMany(chart => Enumerable.Repeat(chart, timesEach)).Select(chart => new RecapPlayBuilder().On(chart))
            .InSessionsOf(100, AMadeUpYear.AMondayEvening.AddDays(day)));
        return new RecapPlayerBuilder().Played(fandom).Played(AMadeUpYear.Charts(50 - plays, 15, song: "Rest")
            .Select(chart => new RecapPlayBuilder().On(chart)).InSessionsOf(40, AMadeUpYear.AMondayEvening.AddDays(30)));
    }
}
