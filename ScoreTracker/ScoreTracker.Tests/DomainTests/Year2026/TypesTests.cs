using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class TypesTests
{
    private static readonly PumbilityHabit NobodysHabit = new(Array.Empty<PoolStretch[]>());
    private static readonly Chart Single = AMadeUpYear.Charts(1, 17)[0];
    private static readonly Chart CoOp = AMadeUpYear.Charts(1, 2, ChartType.CoOp)[0];

    public static TheoryData<Badge2026> AboutDaysAndSessions => new()
    {
        Badge2026.DoYouWorkHere, Badge2026.CantItsThursday, Badge2026.SirWereClosing, Badge2026.JustOneCredit,
        Badge2026.TheNationalAnthem, Badge2026.IsItMondayYet, Badge2026.AWildNameAppeared, Badge2026.OneFolderAtATime,
        Badge2026.TheWholeBuffet, Badge2026.TheUsualPlease, Badge2026.ThisIsntOver
    };

    private static RecapPlayer Playing(int plays, params (Chart Chart, int Plays)[] charts)
    {
        var picks = charts.SelectMany(chart => Enumerable.Repeat(chart.Chart, chart.Plays)).ToArray();
        return new RecapPlayerBuilder().Played(
            AMadeUpYear.Plays(plays, i => i < picks.Length ? picks[i] : Single).InSessionsOf(20));
    }

    private static PlayersYear Holding(RecapPlayer player, params Badge2026[] badges)
    {
        return Holding(player, new EverybodyBuilder(), badges);
    }

    private static PlayersYear Holding(RecapPlayer player, EverybodyBuilder everybody, params Badge2026[] badges)
    {
        return player.Holding(everybody.With(player).Build().Crowd, badges.Select(badge => (badge, .5)).ToArray());
    }

    private static BadgeRanks Among(params (Badge2026 Badge, int Ahead, int Behind)[] others)
    {
        return new BadgeRanks(key => others.Where(badge => badge.Badge == key).SelectMany(badge => PeopleWith(.6, badge.Ahead)
            .Concat(PeopleWith(.4, badge.Behind))));
    }

    private static IEnumerable<(Guid Person, MeasuredBadge Measured)> PeopleWith(double value, int people)
    {
        return Enumerable.Range(0, people).Select(_ => (Guid.NewGuid(), new MeasuredBadge(value, true)));
    }

    private static ChosenType? TypeOf(PlayersYear year, params (Badge2026 Badge, int Ahead, int Behind)[] others)
    {
        return Types.Of(year, Among(others), NobodysHabit);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-001")]
    public void ATypeTakesFiftyPlaysAndABadgeDoesNot()
    {
        Assert.Null(TypeOf(Holding(Playing(49), Badge2026.LeftItOnRead)));
        Assert.Equal(new ChosenType(PlayerType2026.CoolHead, Badge2026.LeftItOnRead),
            TypeOf(Holding(Playing(50), Badge2026.LeftItOnRead)));
        Assert.Equal(new ChosenType(PlayerType2026.WildCard, null), TypeOf(Holding(Playing(50))));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-002")]
    public void StretchFirstNamesNobody()
    {
        Assert.Equal(new ChosenType(PlayerType2026.WildCard, null), TypeOf(Holding(Playing(50), Badge2026.StretchFirst)));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-002")]
    [MemberData(nameof(AboutDaysAndSessions))]
    public void ABadgeAboutDaysOrSessionsSpeaksForATypeFromSeventyPercentWithADate(Badge2026 badge)
    {
        RecapPlayer WithADateOn(int plays) => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(100, _ => Single)
            .Select((play, i) => i < plays ? play : play.WithoutADate()).InSessionsOf(100));

        Assert.Equal(badge, TypeOf(Holding(WithADateOn(70), badge))!.Behind);
        Assert.Equal(new ChosenType(PlayerType2026.WildCard, null), TypeOf(Holding(WithADateOn(69), badge)));
        Assert.Equal(Badge2026.WhatsTheOtherPadFor,
            TypeOf(Holding(WithADateOn(0), badge, Badge2026.WhatsTheOtherPadFor))!.Behind);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-002")]
    [InlineData(Badge2026.LeftItOnRead)]
    [InlineData(Badge2026.ExitStageBreak)]
    public void WhoeverFailedOneChartEightTimesIsNoCoolHead(Badge2026 badge)
    {
        RecapPlayer Failing(int times) => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(60, _ => Single)
            .Select((play, i) => i < times ? play.Failed() : play).InSessionsOf(60));

        Assert.Equal(PlayerType2026.CoolHead, TypeOf(Holding(Failing(7), badge))!.Type);
        Assert.Equal(PlayerType2026.WildCard, TypeOf(Holding(Failing(8), badge))!.Type);
    }

    public static TheoryData<Badge2026, int, string> Floors => new()
    {
        { Badge2026.PlacesToBe, 19, "short cut" }, { Badge2026.AreWeThereYet, 19, "full song" },
        { Badge2026.WhosGotPlayer2, 20, "co-op" }, { Badge2026.WillDanceForTitles, 23, "title" },
        { Badge2026.BanYaRaisedYouRight, 31, "old" }, { Badge2026.MainDancer, 39, "k-pop" }
    };

    private static Chart ChartOf(string kind)
    {
        var chart = new ChartBuilder().WithSongName("Overblow").WithLevel(17);
        return kind switch
        {
            "short cut" => chart.WithSongType(SongType.ShortCut),
            "full song" => chart.WithSongType(SongType.FullSong),
            "co-op" => CoOp,
            "title" => chart.WithSongName("Love is a Danger Zone").WithType(ChartType.Double).WithLevel(21),
            "old" => chart.WithOriginalMix(MixEnum.NxAbsolute),
            _ => chart.WithChannel(Channel.KPop)
        };
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [MemberData(nameof(Floors))]
    public void ABadgeUnderItsFloorCarriesNoType(Badge2026 badge, int floorOfTwoHundred, string kind)
    {
        var chart = ChartOf(kind);

        Assert.Equal(badge, TypeOf(Holding(Playing(200, (chart, floorOfTwoHundred)), badge))!.Behind);
        Assert.Null(TypeOf(Holding(Playing(200, (chart, floorOfTwoHundred - 1)), badge))!.Behind);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-003")]
    public void AnArtistNamesSomebodyFromATenthOfTheirPlays()
    {
        PlayersYear PlayingDoin(int plays)
        {
            var songs = Enumerable.Range(1, 20).Select(i => new ChartBuilder().WithSongName($"Song {i}").WithArtist("Doin").Build())
                .ToArray();
            var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => i % 10 == 0 && i < 160
                ? songs[i / 10] : Single).InSessionsOf(20)).Build();
            return Holding(player, new EverybodyBuilder().With(Playing(400)), Badge2026.FanClubPresident);
        }

        Assert.Equal(PlayerType2026.Loyalist, TypeOf(PlayingDoin(160))!.Type);
        Assert.Equal(PlayerType2026.WildCard, TypeOf(PlayingDoin(161))!.Type);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [InlineData(23, true)]
    [InlineData(22, false)]
    public void TheSameChartAgainIsAHabitFromTwelvePercentRounded(int again, bool isBigEnough)
    {
        var charts = AMadeUpYear.Charts(205, 17);
        var player = new RecapPlayerBuilder().SeenWhole(AMadeUpYear.Plays(205, i => charts[i <= again ? 0 : i])
            .Select(play => play.Judged()).InSessionsOf(41)).Build();

        Assert.Equal(new Share(again, 200), WhatTheyPlayNext.SameChartAfterAPass(Holding(player)));
        Assert.Equal(isBigEnough, TypeOf(Holding(player, Badge2026.ThatOneDidntCount))!.Behind != null);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [InlineData(14, true)]
    [InlineData(13, false)]
    public void HardmodeIsAHabitFromFourteenPercentOfTheCharts(int hardmode, bool isBigEnough)
    {
        var charts = AMadeUpYear.Charts(100, 20);
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(100, i => charts[i]).InSessionsOf(20)).Build();

        var type = TypeOf(Holding(player, new EverybodyBuilder().WithHardmodeCharts(charts.Take(hardmode)),
            Badge2026.EasyModeIsRightThere));

        Assert.Equal(isBigEnough, type!.Behind != null);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [InlineData(20, 0, Badge2026.EverybodysPlayerTwo, true)]
    [InlineData(19, 0, Badge2026.EverybodysPlayerTwo, false)]
    [InlineData(10, 10, Badge2026.EverybodysPlayerTwo, true)]
    [InlineData(49, 0, Badge2026.JoinedAtTheBar, true)]
    [InlineData(48, 0, Badge2026.JoinedAtTheBar, false)]
    [InlineData(48, 40, Badge2026.JoinedAtTheBar, false)]
    public void CompanyIsAFifthWithAnybodyAndAQuarterWithOnePerson(int withOne, int withAnother, Badge2026 badge,
        bool isBigEnough)
    {
        var plays = badge == Badge2026.JoinedAtTheBar ? 200 : 100;
        var charts = AMadeUpYear.Charts(plays, 17);
        RecapPlayer Finishing(int from, int count) => new RecapPlayerBuilder().Played(Enumerable.Range(from, count)
            .Select(i => new RecapPlayBuilder().On(charts[i]).At(AMadeUpYear.AMondayEvening.AddMinutes(4 * i)).Build()));
        var others = new EverybodyBuilder().With(Finishing(0, withOne), Finishing(withOne, withAnother));

        Assert.Equal(isBigEnough, TypeOf(Holding(Finishing(0, plays), others, badge))!.Behind != null);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [InlineData(.25, true)]
    [InlineData(.24, false)]
    public void AnAnthemOpensAQuarterOfTheSessions(double share, bool isBigEnough)
    {
        var player = Playing(60);
        var year = player.Holding(new EverybodyBuilder().With(player).Build().Crowd, (Badge2026.TheNationalAnthem, share));

        Assert.Equal(isBigEnough, TypeOf(year)!.Behind != null);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-003")]
    [InlineData(60, 0, true)]
    [InlineData(59, 0, false)]
    [InlineData(70, 10, true)]
    [InlineData(70, 11, false)]
    public void NewChartsAreAHabitWhenSixtyPercentWereNewOnBothGames(int charts, int passedOnPhoenix, bool isBigEnough)
    {
        var played = AMadeUpYear.Charts(charts, 17);
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(100, i => played[Math.Min(i, charts - 1)]).InSessionsOf(20))
            .Passed(played.Take(passedOnPhoenix), mix: MixEnum.Phoenix).Build();

        Assert.Equal(isBigEnough, TypeOf(Holding(player, Badge2026.NoSecondDates))!.Behind != null);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-004")]
    [InlineData(5, 594, 2)]
    [InlineData(59, 540, 1)]
    [InlineData(0, 99, 2)]
    [InlineData(99, 0, 0)]
    public void ABadgeIsWorthTheLogarithmOfThePlaceOnIt(int ahead, int behind, double worth)
    {
        var year = Holding(Playing(50), Badge2026.WhatsTheOtherPadFor);

        Assert.Equal(worth, Among((Badge2026.WhatsTheOtherPadFor, ahead, behind))
            .Of(year, Badge2026.WhatsTheOtherPadFor).Worth, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-004")]
    public void WhoTiesSharesTheBetterPlaceAndWhereLessIsMoreTheLowestIsFirst()
    {
        var year = Holding(Playing(50), Badge2026.WhatsTheOtherPadFor, Badge2026.JustOneCredit);
        var alike = new BadgeRanks(_ => PeopleWith(.5, 2).Concat(PeopleWith(.4, 97)));

        Assert.Equal(new BadgeRank(1, 100), alike.Of(year, Badge2026.WhatsTheOtherPadFor));
        Assert.Equal(new BadgeRank(4, 10), Among((Badge2026.JustOneCredit, 6, 3)).Of(year, Badge2026.JustOneCredit));
    }

    private static PoolStretch[] PoolOf(int plays, int wasted, int onItsCharts, int playsAfter = 0, int wastedAfter = 0, int onItsChartsAfter = 0)
    {
        PoolPlay[] Plays(int all, int wasted, int onItsCharts) =>
            Enumerable.Range(0, all).Select(i => new PoolPlay(i >= wasted, i < onItsCharts)).ToArray();
        return PumbilityHabit.InStretches([.. Plays(plays, wasted, onItsCharts), .. Plays(playsAfter, wastedAfter, onItsChartsAfter)]);
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-005")]
    [InlineData(26, 10, 9, 4, 15, true)]
    [InlineData(26, 10, 9, 5, 15, false)]
    [InlineData(26, 10, 9, 4, 14, false)]
    [InlineData(400, 100, 100, 49, 131, true)]
    [InlineData(400, 100, 100, 49, 130, false)]
    public void PlayingForPumbilityIsAHabitWhenLittleIsWastedAndTheirBestChartsComeBackOften(int plays, int usuallyWasted,
        int usuallyReturned, int wasted, int returned, bool isClear)
    {
        var habit = new PumbilityHabit([PoolOf(plays, usuallyWasted, usuallyReturned)]);

        Assert.Equal(isClear, habit.IsClear(PoolOf(plays, wasted, returned)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-005")]
    public void EachPlayIsHeldAgainstEverybodysAtTheSamePoint()
    {
        var everybody = new[] { PoolOf(26, 0, 13, 25, 25, 0) };

        Assert.False(new PumbilityHabit(everybody).IsClear(PoolOf(26, 0, 20)));
        Assert.True(new PumbilityHabit(everybody).IsClear(PoolOf(26, 0, 26, 25, 0, 3)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-002")]
    [Trait("Verifies", "Y26TYPE-005")]
    public void ButDoesItCountCarriesATypeOnlyWhereTheHabitIsClear()
    {
        var charts = AMadeUpYear.Charts(60, 17);
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(110, i => charts[i < 60 ? i : 59 - i % 60 % 50])
            .InSessionsOf(20)).Build();
        var year = Holding(player, Badge2026.ButDoesItCount);
        var usual = new PumbilityHabit([PoolOf(60, 60, 0)]);

        Assert.True(usual.IsClearFor(year));
        Assert.Equal(new ChosenType(PlayerType2026.Collector, Badge2026.ButDoesItCount),
            Types.Of(year, Among(), usual));
        Assert.Equal(new ChosenType(PlayerType2026.WildCard, null),
            Types.Of(year, Among(), new PumbilityHabit([PumbilityHabit.InStretches(PumbilityPool.PlaysOnceItIsFull(year.Phoenix2))])));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-006")]
    public void EachTypeRestsOnTheBadgesOfItsRowAndGivesWayToTheOnesInItsLastColumn()
    {
        var spec = SourceTree.ReadAllText("docs/specs/recaps/recap-2026-types-and-years.md");
        var rows = spec[spec.IndexOf("| Type | Badges that carry it |", StringComparison.Ordinal)..].Split('\n').Skip(2)
            .TakeWhile(line => line.StartsWith('|')).Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray()).ToArray();

        Assert.Equal(Enum.GetValues<PlayerType2026>().Length, rows.Length);
        Assert.All(rows, row =>
        {
            var type = Types.All[Enum.Parse<PlayerType2026>(Letters(row[1]), true)];
            Assert.Equal(BadgesIn(row[2].Replace(", or none", string.Empty)), type.CarriedBy);
            Assert.Equal(BadgesIn(row[3]), type.SpokenAgainstBy);
        });
    }

    private static Badge2026[] BadgesIn(string cell)
    {
        return cell.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(name => Enum.Parse<Badge2026>(Letters(name), true)).ToArray();
    }

    private static string Letters(string name)
    {
        return string.Concat(name.Where(char.IsLetterOrDigit));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-006")]
    public void ABadgeThatSpeaksAgainstATypeDoesSoEvenWhereItCanCarryNone()
    {
        var year = Holding(Playing(200, (ChartOf("short cut"), 14)), Badge2026.PlacesToBe, Badge2026.SirWereClosing);

        Assert.Equal(new ChosenType(PlayerType2026.WildCard, null), TypeOf(year));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-007")]
    public void AMasherIsAPumpMashterWhateverElseTheyHold()
    {
        var year = Holding(Playing(60), Badge2026.PumpMashter, Badge2026.WhatsTheOtherPadFor, Badge2026.LeftItOnRead);

        Assert.Equal(new ChosenType(PlayerType2026.PumpMashter, Badge2026.PumpMashter),
            TypeOf(year, (Badge2026.PumpMashter, 39, 460), (Badge2026.WhatsTheOtherPadFor, 1, 498)));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-007")]
    public void TwoBadgesTogetherBeatAStrongerOneAndTheStrongestOfThemIsBehindTheType()
    {
        var year = Holding(Playing(60), Badge2026.BestTwoOutOfThree, Badge2026.ThisIsntOver, Badge2026.BeforeItWasCool);

        Assert.Equal(new ChosenType(PlayerType2026.Grinder, Badge2026.ThisIsntOver), TypeOf(year,
            (Badge2026.BestTwoOutOfThree, 15, 84), (Badge2026.ThisIsntOver, 12, 87), (Badge2026.BeforeItWasCool, 2, 97)));
        Assert.Equal(PlayerType2026.Hipster, TypeOf(year,
            (Badge2026.BestTwoOutOfThree, 24, 75), (Badge2026.ThisIsntOver, 24, 75), (Badge2026.BeforeItWasCool, 2, 97))!.Type);
    }

    [Fact]
    [Trait("Verifies", "Y26-005")]
    public void AWildCardsArtistsAreThoseOfTheSongsTheyPassed()
    {
        Chart By(string artist, int level) => new ChartBuilder().WithSongName($"By {artist}").WithArtist(artist).WithLevel(level).Build();
        var (banYa, shk, unknown) = (By("BanYa", 7), By("SHK", 21), By("Unknown", 12));
        var others = Enumerable.Range(1, 40).Select(i => By($"Artist {i}", 15)).ToArray();
        var player = new RecapPlayerBuilder().Played(banYa, AMadeUpYear.AMondayEvening)
            .Played(By("Doin", 18), AMadeUpYear.AMondayEvening.AddMinutes(4), isBroken: true)
            .Played(others.Append(shk).Append(unknown).Select(chart => new RecapPlayBuilder().On(chart).WithoutADate().Build()))
            .Passed(others.Append(banYa).Append(shk).Append(unknown));
        var lines = new AMadeUpDeck().Lines(player);

        var slide = TheirType.Slide(lines.Year, new ChosenType(PlayerType2026.WildCard, null),
            new PeopleTheyKnow(lines.Year.Year, lines.Others), lines.Others.Everybody);

        Assert.Equal(new WhatTheyPlayed(43, 42, 7, 21), slide.WithoutAHabit);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-008")]
    public void ATypeStaysWhileTheBadgeBehindItIsHeld()
    {
        var wasAGrinder = new ChosenType(PlayerType2026.Grinder, Badge2026.ThisIsntOver);
        ChosenType? Now(params Badge2026[] badges)
        {
            var year = Holding(Playing(60), badges);
            return Types.Of(year, Among((Badge2026.ThisIsntOver, 90, 9), (Badge2026.BeforeItWasCool, 0, 99)),
                NobodysHabit, wasAGrinder);
        }

        Assert.Equal(wasAGrinder, Now(Badge2026.ThisIsntOver, Badge2026.BeforeItWasCool));
        Assert.Equal(PlayerType2026.Hipster, Now(Badge2026.BeforeItWasCool)!.Type);
        Assert.Equal(PlayerType2026.PumpMashter, Now(Badge2026.ThisIsntOver, Badge2026.PumpMashter)!.Type);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-008")]
    public void AWildCardWithNoBadgeBehindItIsChosenAnew()
    {
        var year = Holding(Playing(60), Badge2026.WhatsTheOtherPadFor);

        Assert.Equal(PlayerType2026.Specialist,
            Types.Of(year, Among(), NobodysHabit, new ChosenType(PlayerType2026.WildCard, null))!.Type);
    }
}
