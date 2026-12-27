using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class EverybodyElseTests
{
    private const string ADate = @"\d{4}-\d{2}-\d{2}";
    private const string TheCurveOfTheirYear = "\"byDay\":\\[[^\\]]*\\]";

    private static readonly DateTimeOffset Evening = AMondayEvening;
    private static readonly DateTimeOffset InAugust = new(2026, 8, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly Chart Slam = ChartOf("Slam", 5);
    private static readonly Chart Repentance = ChartOf("Repentance", 6);
    private static readonly Chart Versailles = ChartOf("Versailles", 7);
    private static readonly Chart Conflict = ChartOf("Conflict", 18);
    private static readonly Chart Napalm = ChartOf("Napalm", 19);
    private static readonly Chart CanonD = new ChartBuilder().WithSongName("Canon D").WithType(ChartType.CoOp).WithLevel(2).WithPlayerCount(2).Build();
    private static readonly Chart[] Songs = Charts(120, 17);

    private static RecapPlayerBuilder SomebodyNew(int before = 812)
    {
        return new RecapPlayerBuilder().FirstSeen(InAugust, before).Importing(Evening.AddHours(2));
    }

    private static RecapPlayer[] BehindOn(Chart chart, int people, MixEnum mix = MixEnum.Phoenix2, int best = 900_000)
    {
        return Enumerable.Range(0, people).Select(_ => new RecapPlayerBuilder().Passed(chart, best, mix).Build()).ToArray();
    }

    private static RecapPlayerBuilder On(MixEnum mix, params (Chart Chart, int? Score)[] passed)
    {
        return passed.Aggregate(new RecapPlayerBuilder(), (player, one) => player.Played(one.Chart, Evening, score: one.Score, mix: mix)
            .Passed(one.Chart, one.Score, mix));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-001")]
    public void AnOldPlayersFirstPhoenix2ImportOpensWithTheCover()
    {
        var deck = DeckOf(new RecapPlayerBuilder().FirstSeen(InAugust.AddYears(-2)).Importing(new DateTimeOffset(2027, 1, 9, 20, 0, 0, TimeSpan.Zero))
            .Played(Slam, Evening).Passed(Slam));

        Assert.NotNull(deck.Cover);
        Assert.Null(deck.Hello);
        Assert.Null(deck.Brought);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-003")]
    [Trait("Verifies", "Y26OTHER-008")]
    public void TheDoorCountsEverybodySeenBeforeAndRiseHasAKeyboardUnderIt()
    {
        Assert.Equal(new HelloSlide(813, false), DeckOf(SomebodyNew().Played(Slam, Evening).Passed(Slam)).Hello);
        Assert.Equal(new HelloSlide(1, true), DeckOf(new RecapPlayerBuilder().FirstSeen(InAugust).Played(Slam, Evening, mix: MixEnum.Rise)
            .Passed(Slam, mix: MixEnum.Rise)).Hello);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-004")]
    public void TheBoardsAreThoseOfTheLastFinishedWeekBeforeTheFirstImportAndSixWeeksAreDrawn()
    {
        var player = SomebodyNew().Played(Slam, Evening).Passed(Slam);
        for (var week = 9; week >= 1; week--) player.OnBoardsIn(Evening.AddDays(-7 * week), 40 - week);

        var slide = DeckOf(player.OnBoardsIn(Evening.AddHours(3), 200, 2)).NameGotHereFirst!;

        Assert.Equal([34, 35, 36, 37, 38, 39], slide.Weeks.Select(week => week.Boards));
        Assert.Equal(new DateOnly(2026, 9, 14), slide.Weeks[^1].Day);
        Assert.Null(slide.BestPlace);
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-004")]
    [InlineData(61, null, null, false)]
    [InlineData(60, null, 60, false)]
    [InlineData(300, 60, 60, true)]
    [InlineData(300, 61, null, false)]
    [InlineData(12, 12, 12, true)]
    [InlineData(12, 13, 12, false)]
    public void TheBestPlaceIsToldFromSixtyUpWithItsChartWhenItIsTheirPlaceInTheWorld(int then, int? since, int? told, bool withItsChart)
    {
        var player = SomebodyNew().Played(Slam, Evening).Passed(Slam).OnBoardsIn(Evening.AddDays(-1), 3, then);
        if (since is { } place) player.Placed(Conflict, place);

        var slide = DeckOf(player, new RecapPlayerBuilder().Passed(Conflict)).NameGotHereFirst!;

        Assert.Equal((told, withItsChart ? Conflict.Id : (Guid?)null), (slide.BestPlace, slide.ChartOfTheBestPlace));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-004")]
    public void NobodysNameGotHereFirstWithoutABoardOrAnImport()
    {
        Assert.Null(DeckOf(SomebodyNew().Played(Slam, Evening).Passed(Slam)).NameGotHereFirst);
        Assert.Null(DeckOf(SomebodyNew().Played(Slam, Evening).Passed(Slam).OnBoardsIn(Evening.AddHours(3), 9)).NameGotHereFirst);
        Assert.Null(DeckOf(new RecapPlayerBuilder().FirstSeen(InAugust).Played(Slam, Evening).Passed(Slam).OnBoardsIn(Evening.AddDays(-1), 9))
            .NameGotHereFirst);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-004")]
    [Trait("Verifies", "Y26-019")]
    public void TheirPlaceInTheWorldIsNotToldAgainBehindADoor()
    {
        IReadOnlyList<MoreDoor> DoorsOf(RecapPlayerBuilder player) => DeckOf(player.Played(Plays(60, i => Songs[i % 9]).InSessionsOf(20))
            .Passed(Songs.Take(9)).Placed(Songs[5], 40)).More!.Doors;

        Assert.Contains(DoorsOf(new RecapPlayerBuilder()), door => door is MoreDoor.WorldFamous);
        Assert.DoesNotContain(DoorsOf(SomebodyNew().OnBoardsIn(Evening.AddDays(-1), 9)), door => door is MoreDoor.WorldFamous);
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26OTHER-005")]
    public void TheDayOfTheirFirstPlayIsTheirOwn()
    {
        var afterMidnight = Evening.AddHours(5.5);

        var deck = DeckOf(SomebodyNew().Played(Slam, afterMidnight).Played(Repentance, afterMidnight.AddDays(2).AddHours(-1)).Passed(Slam).Passed(Repentance));

        Assert.Equal(new DateOnly(2026, 9, 21), deck.Brought!.Since);
        Assert.Equal(new FirstPlay(Slam.Id, new DateOnly(2026, 9, 21)), Assert.IsType<WhatHappened.TheDebut>(deck.Year!.What).FirstPlay);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-005")]
    public void ThreeSongsAllPassedAreUndefeatedAndToldByName()
    {
        var brought = DeckOf(SomebodyNew().Played(Repentance, Evening.AddMinutes(4), score: 940_000).Played(Slam, Evening, score: 930_000)
            .Played(Versailles, Evening.AddMinutes(8), score: 920_000).Passed(Versailles, 920_000).Passed(Slam, 930_000).Passed(Repentance, 940_000))
            .Brought!;

        Assert.Equal((MixEnum.Phoenix2, 3, 3, new DateOnly(2026, 9, 21), true), (brought.Mix, brought.Plays, brought.PassedCharts, brought.Since, brought.IsUndefeated));
        Assert.Equal([new ScoreOnAMix(MixEnum.Phoenix2, Slam.Id, 930_000), new ScoreOnAMix(MixEnum.Phoenix2, Repentance.Id, 940_000),
            new ScoreOnAMix(MixEnum.Phoenix2, Versailles.Id, 920_000)], brought.ChartsByName);
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-005")]
    [InlineData(19, false, true)]
    [InlineData(20, false, false)]
    [InlineData(19, true, false)]
    public void OnlyAShortStartWithoutAFailIsUndefeated(int plays, bool withAFail, bool isUndefeated)
    {
        var played = Plays(plays, i => Songs[i]);
        if (withAFail) played[3].Failed();

        var brought = DeckOf(SomebodyNew().Played(played.InSessionsOf(20)).Passed(Songs.Take(plays))).Brought!;

        Assert.Equal((isUndefeated, 0), (brought.IsUndefeated, brought.ChartsByName.Count));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-005")]
    [InlineData(0, 4, null, null)]
    [InlineData(0, 5, null, 5)]
    [InlineData(1, 5, 1, null)]
    public void TheLastLineIsTheirChartsOnRiseOrElseTheirTitlesFromFiveUp(int onRise, int titles, int? chartsTold, int? titlesTold)
    {
        var names = Phoenix2TitleList.BuildList().Take(titles).Select(title => title.Name);
        var onPhoenix2 = DeckOf(SomebodyNew().Played(Slam, Evening).Passed(Slam).Holding(names).Passed(Songs.Take(onRise), mix: MixEnum.Rise)).Brought!;
        var onPhoenix = DeckOf(new RecapPlayerBuilder().FirstSeen(InAugust).Played(Slam, Evening, mix: MixEnum.Phoenix).Passed(Slam, mix: MixEnum.Phoenix)
            .WithTitlesOnPhoenix(titles).Passed(Songs.Take(onRise), mix: MixEnum.Rise)).Brought!;

        Assert.All(new[] { onPhoenix2, onPhoenix }, brought => Assert.Equal((chartsTold, titlesTold), (brought.ChartsOnRise, brought.Titles)));
        Assert.Equal((MixEnum.Phoenix, 1, null, null, 0), (onPhoenix.Mix, onPhoenix.PassedCharts, onPhoenix.Plays, onPhoenix.Since, onPhoenix.ChartsByName.Count));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-005")]
    public void OnRiseAloneItIsTheChartsByNameUpToFourAndThePerfectGames()
    {
        RecapPlayerBuilder Passing(int charts) => On(MixEnum.Rise, [.. Songs.Take(charts).Select((song, i) => (song, (int?)(i == 1 ? 1_000_000 : 950_000)))])
            .FirstSeen(InAugust);

        var (four, five, one) = (DeckOf(Passing(4)).Brought!, DeckOf(Passing(5)).Brought!, DeckOf(Passing(1)).Brought!);

        Assert.Equal((MixEnum.Rise, 4, null, 4, 1), (four.Mix, four.PassedCharts, four.Plays, four.ChartsByName.Count, four.PerfectGames));
        Assert.Equal((5, 0), (five.PassedCharts, five.ChartsByName.Count));
        Assert.Null(one.PerfectGames);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-005")]
    [Trait("Verifies", "Y26OTHER-019")]
    public void ChartsPassedWithoutAScoreAreCountedAndNotNamed()
    {
        var brought = DeckOf(SomebodyNew().Played(Slam, Evening, false).Played(Conflict, Evening, false, null).Passed(Slam).Passed(Conflict, null)).Brought!;

        Assert.Equal((2, 2, null, 0), (brought.Plays, brought.PassedCharts, brought.Since, brought.ChartsByName.Count));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-006")]
    [InlineData(9, false)]
    [InlineData(10, true)]
    public void TheyAreAheadOfTenPeopleOrMore(int people, bool isTold)
    {
        var ahead = DeckOf(SomebodyNew().Played(Slam, Evening, score: 931_000).Passed(Slam, 931_000), BehindOn(Slam, people)).Ahead;

        Assert.Equal(isTold ? new AheadSlide(people, new ScoreOnAMix(MixEnum.Phoenix2, Slam.Id, 931_000), true) : null, ahead);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-006")]
    public void OnlySomebodyNewOnPhoenix2IsAlreadyAheadAndFiftyPlaysAreEnoughWithoutIt()
    {
        RecapPlayerBuilder Playing(int plays, MixEnum mix = MixEnum.Phoenix2) => new RecapPlayerBuilder().Played(Plays(plays, i => Songs[i]).InSessionsOf(20), mix)
            .Passed(Slam, 931_000, mix);
        var others = BehindOn(Slam, 24).Concat(BehindOn(Slam, 30, MixEnum.Phoenix)).ToArray();

        Assert.False(DeckOf(Playing(49), others).Ahead!.IsAlready);
        Assert.Null(DeckOf(Playing(50), others).Ahead);
        Assert.Equal(new AheadSlide(30, new ScoreOnAMix(MixEnum.Phoenix, Slam.Id, 931_000), false),
            DeckOf(Playing(60, MixEnum.Phoenix).FirstSeen(InAugust), others).Ahead);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-007")]
    [Trait("Verifies", "Y26-001")]
    public void AYearOnPhoenixAloneHasNoTypeNoBadgeAndNoWholeSet()
    {
        var (_, recaps) = new EverybodyBuilder().With(BehindOn(Slam, 40, MixEnum.Phoenix)).With(new RecapPlayerBuilder().Played(Plays(60, _ => Slam)
            .InSessionsOf(20), MixEnum.Phoenix).Passed(Slam, mix: MixEnum.Phoenix)).WorkedOut();
        var recap = recaps.Values.Single(one => one.Deck.Cover != null && one.Deck.Ahead != null);

        Assert.Equal(new RecapDeck(recap.Deck.Facts)
        {
            Cover = recap.Deck.Cover, Numbers = recap.Deck.Numbers, Year = recap.Deck.Year, HardestPass = recap.Deck.HardestPass, Ahead = recap.Deck.Ahead,
            Card = recap.Deck.Card, Next = WhatComesNext.Phoenix2, KnownFrom = recap.Deck.KnownFrom, SongsWith = recap.Deck.SongsWith,
            Communities = recap.Deck.Communities
        }, recap.Deck);
        Assert.Equal((null, 0, 0), (recap.Summary.Type, recap.Summary.Badges.Count, recap.Summary.Achievements.Count));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-007")]
    [InlineData(5, 5, true)]
    [InlineData(4, 5, false)]
    [InlineData(5, 4, false)]
    public void OnPhoenixAloneItIsBothDoorsOrNone(int coOps, int onXxToo, bool areThere)
    {
        var player = On(MixEnum.Phoenix, [.. Songs.Take(6).Select((song, i) => (song, (int?)(900_000 + i)))])
            .Passed(Charts(coOps, 2, ChartType.CoOp), mix: MixEnum.Phoenix);
        foreach (var chart in Songs.Take(onXxToo)) player.WithAScoreOn(MixEnum.XX, chart);

        var more = DeckOf(player.WithAScoreOn(MixEnum.XX, Songs[5], isBroken: true)).More;

        Assert.Equal(areThere, more != null);
        if (more == null) return;

        Assert.Equal(5, Assert.IsType<MoreDoor.WhosGotPlayer2>(more.Doors[0]).CoOpsOnPhoenix);
        var cabinet = Assert.IsType<MoreDoor.ThirdCabinetsTheCharm>(more.Doors[1]);
        Assert.Equal((5, MixEnum.Phoenix, 2), (cabinet.Charts, cabinet.Newest, more.Doors.Count));
        Assert.Equal(Songs.Take(5).Reverse().Select((song, i) => new ThenAndNow(song.Id, null, 900_004 - i)), cabinet.Best);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-008")]
    public void AYearOnRiseAloneIsMadeFromRiseAndSaysNothingOfAPad()
    {
        var player = On(MixEnum.Rise, [.. Songs.Take(40).Select(song => (song, (int?)950_000))]).FirstSeen(InAugust).From("Peru").Build();
        var mates = Enumerable.Range(0, 5).Select(_ => new RecapPlayerBuilder().From("Peru").Played(Slam, Evening).Passed(Slam).Build()).ToArray();

        var deck = new EverybodyBuilder().With(mates).With(player).WithACommunityOf([.. mates, player]).WorkedOut().Recaps[player.Id].Deck;

        Assert.True(deck.Hello!.IsOnKeyboard);
        Assert.IsType<WhatHappened.TheDebut>(deck.Year!.What);
        Assert.Equal(MixEnum.Rise, deck.HardestPass!.Mix);
        Assert.Equal((5, 1), (deck.Flag!.Others.Count, deck.Community!.PlayersOnRise));
        Assert.Equal(WhatComesNext.KeepTheWatcherOpen, deck.Next);
        Assert.Equal(new RecapDeck(deck.Facts)
        {
            Hello = deck.Hello, Brought = deck.Brought, Numbers = deck.Numbers, Year = deck.Year, HardestPass = deck.HardestPass, Rise = deck.Rise,
            OlderMixes = deck.OlderMixes, Flag = deck.Flag, Communities = deck.Communities, Card = deck.Card, Next = deck.Next,
            KnownFrom = deck.KnownFrom, SongsWith = deck.SongsWith
        }, deck);
        Assert.All(deck.Card!.Proofs.Cast<PlainProof>(), proof => Assert.Equal(MixEnum.Rise, proof.Mix));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-008")]
    [Trait("Verifies", "Y26-011")]
    public void OnRiseAloneTheSlideTakesATopScoreOrFeetToCompareAndIsNeverShoesOff()
    {
        var others = BehindOn(Songs[0], 2, MixEnum.Rise);
        var six = On(MixEnum.Rise, [.. Songs.Take(6).Select(song => (song, (int?)950_000))]);
        var withAPast = On(MixEnum.Rise, [.. Songs.Take(6).Select(song => (song, (int?)950_000))]).Passed(Songs.Take(6), 900_000, MixEnum.Phoenix);

        Assert.Null(DeckOf(six).Rise);
        Assert.Equal((1, true), (DeckOf(On(MixEnum.Rise, (Songs[0], 950_000)), others).Rise!.TopScores,
            DeckOf(On(MixEnum.Rise, (Songs[0], 950_000)), others).Rise!.PassedChartsAreToldElsewhere));
        Assert.Equal((0, 6), (DeckOf(withAPast).Rise!.TopScores, DeckOf(withAPast).Rise!.PlayedBothWays!.HandsWon));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-010")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void TheHardestPassIsTheHighestLevelThenTheBestScoreOfEverythingOnRecord(MixEnum mix)
    {
        var alsoNineteen = ChartOf("Vector", 19);
        var player = On(mix, (Slam, 999_000)).Passed(Napalm, 910_000, mix).Passed(alsoNineteen, 905_000, mix).Passed(ChartOf("No score", 24), null, mix);
        if (mix == MixEnum.Phoenix) player.Passed(CanonD, 1_000_000, mix);

        Assert.Equal(new ScoreOnAMix(mix, Napalm.Id, 910_000), DeckOf(player).HardestPass);
    }

    private static IReadOnlyList<Proof> CardOf(RecapPlayerBuilder player, params RecapPlayer[] others)
    {
        return DeckOf(player, others).Card!.Proofs;
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-011")]
    public void TheCardOfAYearOnPhoenixGoesDownItsColumn()
    {
        var others = BehindOn(Conflict, 40, MixEnum.Phoenix);
        RecapPlayerBuilder Passing(int? slam) => On(MixEnum.Phoenix, (Slam, slam), (Conflict, 950_000), (Napalm, 910_000));
        const MixEnum on = MixEnum.Phoenix;
        var hardest = new PlainProof.HardestPass(Napalm.Id, 910_000) { Mix = on };
        var ahead = new PlainProof.AheadOf(40, Conflict.Id) { Mix = on };

        Assert.Equal([hardest, ahead, new PlainProof.BestScore(970_000, Slam.Id) { Mix = on }], CardOf(Passing(970_000), others));
        Assert.Equal([hardest, ahead, new PlainProof.PerfectGame(Slam.Id) { Mix = on }], CardOf(Passing(1_000_000), others));
        Assert.Equal([hardest, ahead, new PlainProof.PerfectGames(2) { Mix = on }],
            CardOf(Passing(1_000_000).Passed(Versailles, 1_000_000, on), others));
        Assert.Equal([hardest, new PlainProof.BestScore(950_000, Conflict.Id) { Mix = on }, new PlainProof.ChartsPassedOnPhoenix(3) { Mix = on }], CardOf(Passing(null)));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-011")]
    public void NoSongIsOnTheCardTwice()
    {
        var shortCut = ChartOf("Napalm - SHORT CUT -", 12);

        var card = CardOf(On(MixEnum.Phoenix, (Napalm, 990_000), (shortCut, 999_000)));

        Assert.Equal([new PlainProof.HardestPass(Napalm.Id, 990_000) { Mix = MixEnum.Phoenix }, new PlainProof.ChartsPassedOnPhoenix(2) { Mix = MixEnum.Phoenix }], card);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-011")]
    public void TheCardOfAYearOnRiseGoesDownItsColumn()
    {
        const MixEnum on = MixEnum.Rise;
        var others = BehindOn(Slam, 2, on).Concat(BehindOn(Conflict, 2, on)).ToArray();
        var hardest = new PlainProof.HardestPass(Napalm.Id, 910_000) { Mix = on };
        RecapPlayerBuilder Passing(int slam = 950_000, int conflict = 890_000) => On(on, (Napalm, 910_000), (Slam, slam), (Conflict, conflict));
        var owed = new RecapPlayBuilder().On(Versailles).Judged(812, 30, 5, 0, 1);
        var not = new RecapPlayBuilder().On(Repentance).Judged(1_400, 30, 5, 1, 1);

        Assert.Equal([new PlainProof.TopScoreOnRise(Slam.Id, 950_000) { Mix = on }, hardest, new PlainProof.ChartsPassedOnRise(3) { Mix = on }],
            CardOf(Passing(), others));
        Assert.Equal([new PlainProof.TopScoresOnRise(2) { Mix = on }, hardest, new PlainProof.PerfectGames(2) { Mix = on }],
            CardOf(Passing(1_000_000, 1_000_000), others));
        Assert.Equal([hardest, new PlainProof.OwesYouOne(Versailles.Id, 848) { Mix = on }, new PlainProof.ChartsPassedOnRise(4) { Mix = on }],
            CardOf(Passing().Played([owed, not], on).Passed(Versailles, 940_000, on)));
        Assert.Equal([hardest with { ChartId = Slam.Id, Score = 1_000_000 }, new PlainProof.ChartsPassedOnRise(1) { Mix = on }], CardOf(On(on, (Slam, 1_000_000))));
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-012")]
    [InlineData(MixEnum.Phoenix, true, false, WhatComesNext.ImportAfterEverySession)]
    [InlineData(MixEnum.Phoenix, false, false, WhatComesNext.Phoenix2)]
    [InlineData(MixEnum.Rise, true, false, WhatComesNext.KeepTheWatcherOpen)]
    [InlineData(MixEnum.Rise, true, true, WhatComesNext.Phoenix2)]
    [InlineData(MixEnum.Rise, false, false, WhatComesNext.Phoenix2)]
    [InlineData(MixEnum.Phoenix2, true, false, null)]
    [InlineData(MixEnum.Phoenix2, false, false, null)]
    public void WhatComesNextDependsOnTheGameAndOnWhoIsNew(MixEnum mix, bool isNew, bool hasAPastOnAPad, WhatComesNext? next)
    {
        var player = On(mix, (Slam, 950_000)).FirstSeen(isNew ? InAugust : InAugust.AddYears(-3));
        if (hasAPastOnAPad) player.WithAScoreOn(MixEnum.XX, Slam);

        Assert.Equal(next, DeckOf(player).Next);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-008")]
    [Trait("Verifies", "Y26OTHER-011")]
    public void AYearOfFailsOnOneGameSaysNoZero()
    {
        RecapPlayer Failing(MixEnum mix) => new RecapPlayerBuilder().Played(Slam, Evening, isBroken: true, mix: mix).WithAScoreOn(MixEnum.XX, Slam).Build();

        var (onRise, onPhoenix) = (DeckOf(Failing(MixEnum.Rise)), DeckOf(Failing(MixEnum.Phoenix)));

        Assert.True(onRise.Cover!.IsOnKeyboard);
        Assert.All(new[] { onRise, onPhoenix }, deck => Assert.Equal((0, true, true), (deck.Card!.Proofs.Count, deck.HardestPass == null, deck.Rise == null)));
        Assert.Null(DeckOf(SomebodyNew().Played(Slam, Evening, isBroken: true, mix: MixEnum.Phoenix).WithAScoreOn(MixEnum.XX, Slam)).Brought);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-013")]
    public void TheUsualImportIsThePlayerInTheMiddleOfThoseWhoImportedOnASingleDay()
    {
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).ToArray();
        RecapPlayer Importing(int plays, int passed, int held, params int[] days) => new RecapPlayerBuilder().Played(Plays(plays, i => Songs[i]).InSessionsOf(20))
            .Passed(Songs.Take(passed)).Holding(titles.Take(held)).Importing(days.Select(day => Evening.AddDays(day)).ToArray()).Build();

        var shared = new EverybodyBuilder().With(Importing(9, 4, 1, 0), Importing(30, 20, 8, 3), Importing(80, 60, 30, 5), Importing(110, 90, 40, 0, 1),
            Importing(3, 1, 0)).WorkedOut().Shared;

        Assert.Equal(new UsualImport(30, 20, 8), shared.UsualImport);
        Assert.Null(new EverybodyBuilder().With(Importing(3, 1, 0)).WorkedOut().Shared.UsualImport);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-019")]
    public void WhoeverHasNoDateReadsNothingAboutDaysTimesOrSessions()
    {
        RecapPlayer FromASpreadsheet(MixEnum mix) => new RecapPlayerBuilder().Played(Songs.Take(60).Append(Conflict).Append(Conflict)
            .Select(song => new RecapPlayBuilder().On(song).WithoutADate().Build()), mix).Passed(Songs.Take(60), mix: mix).Passed(Conflict, 990_000, mix)
            .FirstSeen(InAugust).From("Peru").Build();
        var others = Enumerable.Range(0, 12).Select(_ => new RecapPlayerBuilder().Played(Plays(60, i => Songs[i]).InSessionsOf(20)).Passed(Songs.Take(60), 900_000)
            .Passed(Songs.Take(60), 900_000, MixEnum.Phoenix).Build()).ToArray();

        var decks = new[] { MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise }.Select(mix => DeckOf(FromASpreadsheet(mix), others)).ToArray();

        Assert.All(decks, deck =>
        {
            Assert.NotNull(deck.Year);
            Assert.NotEmpty(deck.Card!.Proofs);
            Assert.DoesNotMatch(ADate, Regex.Replace(RecapJson.Write(deck with { Facts = [] }), TheCurveOfTheirYear, string.Empty, RegexOptions.None,
                TimeSpan.FromSeconds(1)));
            Assert.DoesNotContain(deck.More?.Doors ?? [], door => door is MoreDoor.WhereTheTimeWent or MoreDoor.StuckInYourFeet or MoreDoor.DancePartner);
        });
        Assert.NotNull(decks[0].Type);
    }

    public static TheoryData<string> TheShortestDecks => ["one play", "one play of somebody new", "best scores alone", "one pass on Phoenix", "one pass on Rise"];

    [Theory]
    [Trait("Verifies", "Y26-001")]
    [MemberData(nameof(TheShortestDecks))]
    public void TheShortestDeckHasSixSlides(string whose)
    {
        var deck = DeckOf(whose switch
        {
            "one play" => On(MixEnum.Phoenix2, (Slam, 950_000)),
            "one play of somebody new" => SomebodyNew().Played(Slam, Evening).Passed(Slam),
            "best scores alone" => new RecapPlayerBuilder().Passed(Slam),
            "one pass on Phoenix" => On(MixEnum.Phoenix, (Slam, 950_000)),
            _ => On(MixEnum.Rise, (Slam, 950_000))
        });

        var slides = new object?[]
        {
            deck.Cover, deck.Hello, deck.NameGotHereFirst, deck.Brought, deck.Goodbye, deck.Ahead, deck.Year, deck.Type, deck.Early, deck.HardestPass, deck.Grudge,
            deck.Rise, deck.OlderMixes, deck.CoOps, deck.Flag, deck.Community, deck.Card, deck.More, deck.TheWholeSet, deck.Next
        }.Count(slide => slide != null);
        const int pickAFlag = 1;

        Assert.InRange(slides + pickAFlag, 6, 8);
        Assert.NotEmpty(deck.Card!.Proofs);
    }
}
