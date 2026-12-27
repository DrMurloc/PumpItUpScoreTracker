using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class Deck2026Tests
{
    private static readonly DateTimeOffset Evening = AMondayEvening;
    private static readonly Chart[] Songs = Charts(120, 17);
    private static readonly Chart Conflict = ChartOf("Conflict", 18);

    private static RecapPlayerBuilder Playing(int plays, DateTimeOffset? from = null)
    {
        return new RecapPlayerBuilder().Played(Plays(plays, i => Songs[i]).InSessionsOf(20, from)).Passed(Songs.Take(plays));
    }

    [Fact]
    [Trait("Verifies", "Y26-001")]
    public void FiftyPlaysAndNoMoreAreACoverAYearATypeAndACard()
    {
        var deck = DeckOf(Playing(50).Passed(Charts(12, 9), mix: MixEnum.Phoenix));

        Assert.NotNull(deck.Cover);
        Assert.NotNull(deck.Year);
        Assert.NotNull(deck.Type);
        Assert.NotNull(deck.Card);
        Assert.Equal(new RecapDeck(deck.Facts)
        {
            Cover = deck.Cover, Numbers = deck.Numbers, Year = deck.Year, Type = deck.Type, Card = deck.Card, More = deck.More,
            TheWholeSet = deck.TheWholeSet, KnownFrom = deck.KnownFrom, SongsWith = deck.SongsWith, Communities = deck.Communities
        }, deck);
    }

    [Fact]
    [Trait("Verifies", "Y26-001")]
    [Trait("Verifies", "Y26-006")]
    public void UnderFiftyPlaysItsTooEarlyForAType()
    {
        Assert.Equal((true, true), (DeckOf(Playing(38)).Early != null, DeckOf(Playing(38)).Type == null));
        Assert.Null(DeckOf(Playing(50)).Early);
    }

    [Fact]
    [Trait("Verifies", "Y26-002")]
    public void TheCoverNamesEveryGameOfTheYearTheOneWithTheMostChartsFirst()
    {
        var older = Playing(3).Played(Plays(9, i => Songs[i]).InSessionsOf(9), MixEnum.Phoenix)
            .Played(Conflict, Evening, mix: MixEnum.Rise).Passed(Conflict, mix: MixEnum.Rise).Build();
        var thisYear = older.Scores with
        {
            OlderMixes = [.. Songs.Take(5).Select(chart => new KeptRecord(older.Id, MixEnum.XX, chart.Id, null, null, false, Evening)),
                new KeptRecord(older.Id, MixEnum.Prime2, Conflict.Id, null, null, false, Evening.AddYears(-3))]
        };

        var cover = DeckOf(older with { Scores = thisYear }).Cover!;

        Assert.Equal([MixEnum.Phoenix, MixEnum.XX, MixEnum.Phoenix2, MixEnum.Rise], cover.Mixes);
        Assert.False(cover.IsOnKeyboard);
        Assert.True(DeckOf(new RecapPlayerBuilder().Played(Conflict, Evening, mix: MixEnum.Rise).Passed(Conflict, mix: MixEnum.Rise))
            .Cover!.IsOnKeyboard);
    }

    [Theory]
    [Trait("Verifies", "Y26-001")]
    [Trait("Verifies", "Y26OTHER-001")]
    [InlineData(7, 1, 2, true)]
    [InlineData(7, 1, 3, false)]
    [InlineData(6, 30, 2, false)]
    public void SomebodyFirstSeenSinceJulyWithImportsOnTwoDaysIsWelcomedInPlaceOfTheCover(int month, int day, int importDays, bool isWelcomed)
    {
        var imports = Enumerable.Range(0, importDays).SelectMany(i => new[] { Evening.AddDays(i), Evening.AddDays(i).AddHours(1) }).ToArray();

        var deck = DeckOf(Playing(5).FirstSeen(new DateTimeOffset(2026, month, day, 12, 0, 0, TimeSpan.Zero)).Importing(imports));

        Assert.Equal((isWelcomed, isWelcomed, !isWelcomed), (deck.Hello != null, deck.Brought != null, deck.Cover != null));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-001")]
    public void ANewcomerStaysNewHoweverOftenTheyImportInJanuary()
    {
        var newYear = RecapEditions.Year2026.Until;
        var imports = new[] { newYear.AddDays(-12), newYear.AddDays(-1), newYear, newYear.AddDays(9) };

        var deck = DeckOf(Playing(5).FirstSeen(newYear.AddDays(-12)).Importing(imports));

        Assert.NotNull(deck.Hello);
    }

    [Theory]
    [Trait("Verifies", "Y26-003")]
    [InlineData(50, 10, true)]
    [InlineData(49, 10, false)]
    [InlineData(50, 9, false)]
    public void GoodbyeIsForWhoLeftFiftyPassesAndPlayedTenSongsSince(int left, int since, bool saysGoodbye)
    {
        var goodbye = DeckOf(Playing(since, Evening.AddDays(9)).Played(Songs[0], Evening.AddDays(-20)).Passed(Songs.Take(left), mix: MixEnum.Phoenix)
            .Played(Songs[1], Evening.AddDays(-3), mix: MixEnum.Phoenix).Played(Songs[2], Evening, mix: MixEnum.Phoenix)).Goodbye;

        Assert.Equal(saysGoodbye ? new GoodbyeSlide(50, new LastSong(new DateOnly(2026, 9, 21), Songs[2].Id)) : null, goodbye);
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26-003")]
    public void TheDayOfTheLastSongOnPhoenixIsThePlayersOwn()
    {
        var beforeMidnight = Evening.AddMinutes(290);

        var goodbye = DeckOf(Playing(12, beforeMidnight.AddDays(9)).Passed(Songs.Take(50), mix: MixEnum.Phoenix)
            .Played(Songs[1], beforeMidnight, mix: MixEnum.Phoenix).Played(Songs[2], beforeMidnight.AddMinutes(20), mix: MixEnum.Phoenix)).Goodbye!;

        Assert.Equal(new LastSong(new DateOnly(2026, 9, 21), Songs[2].Id), goodbye.LastSong);
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    public void TheLastSongOnPhoenixCanBeFromAYearBeforeAndIsLeftOutWhenPhoenix2DroppedIt()
    {
        var player = Playing(12).Passed(Charts(70, 12), mix: MixEnum.Phoenix).Build();
        RecapPlayer LastPlaying(Guid chart) => player with
        {
            LastDatedPhoenixPlayBefore = new PlayBuilder().By(player.Id).Playing(MixEnum.Phoenix).On(chart).At(new DateTimeOffset(2025, 11, 2, 23, 30, 0, TimeSpan.Zero))
        };

        Assert.Equal(new GoodbyeSlide(70, new LastSong(new DateOnly(2025, 11, 2), Songs[3].Id)), DeckOf(LastPlaying(Songs[3].Id)).Goodbye);
        Assert.Equal(new GoodbyeSlide(70, null), DeckOf(LastPlaying(Guid.NewGuid())).Goodbye);
        Assert.Equal(new GoodbyeSlide(70, null), DeckOf(player).Goodbye);
    }

    private static RecapPlayBuilder Lost(int hit = 700)
    {
        return new RecapPlayBuilder().On(Conflict).Judged(hit, 0, 0, 0, 1_050 - hit).Failed();
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    public void ARunNobodyWasOnThePadForOrAStoppedOneIsNoFail()
    {
        GrudgeSlide? Grudge(params RecapPlayBuilder[] runs) => DeckOf(Playing(12).Played(runs.InSessionsOf(50, Evening.AddDays(3)))).Grudge;
        var won = new RecapPlayBuilder().On(Conflict);

        Assert.Null(Grudge(Lost(), Lost(), Lost(), Lost(), Lost(12)));
        Assert.Null(Grudge(Lost(), Lost(), Lost(), Lost(), new RecapPlayBuilder().On(Conflict).Judged().Stopped()));
        Assert.Null(Grudge(Lost(), Lost(), Lost(), Lost(), Lost(52)));
        var grudge = Grudge(Lost(), Lost(), Lost(12), won, Lost(), Lost(), Lost(53))!;
        Assert.Equal((Conflict.Id, "FFPFFF"), (grudge.ChartId, string.Concat(grudge.Passes.Select(isPassed => isPassed ? 'P' : 'F'))));
    }

    [Fact]
    [Trait("Verifies", "Y26-008")]
    [Trait("Verifies", "Y26-014")]
    public void TheGrudgeMatchTellsItsChartItselfAndTheCardTellsAnother()
    {
        RecapPlayerBuilder Losing(int times) => Playing(60).Played(Plays(times, _ => Conflict).Select(play => play.Failed()).InSessionsOf(50, Evening.AddDays(30)))
            .Passed(Conflict, 990_000);
        var more = Playing(60).Played(Plays(9, _ => Conflict).Select(play => play.Failed()).InSessionsOf(50)).Build();

        var (match, slide) = (DeckOf(Losing(8)), DeckOf(Losing(7), more));

        Assert.IsType<WhatHappened.TheGrudgeMatch>(match.Year!.What);
        Assert.Null(match.Grudge);
        Assert.NotNull(slide.Grudge);
        Assert.All(new[] { match, slide }, deck => Assert.DoesNotContain(deck.Card!.Proofs, proof => proof is PlainProof.HardestPass));
    }

    private static Chart From(MixEnum mix, string song)
    {
        return new ChartBuilder().WithSongName(song).WithOriginalMix(mix).WithLevel(9).Build();
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void SongsCountForTheMixTheyFirstAppearedInAndRiseIsNoneOfThem()
    {
        var mixes = OlderMixes.CameOutIn.Keys.Where(mix => mix.DisplayOrder() < MixEnum.Phoenix.DisplayOrder()).ToArray();
        var songs = mixes.Select(mix => From(mix, $"Song of {mix}")).ToArray();
        var onRiseToo = From(MixEnum.Rise, "Brand New");
        var player = new RecapPlayerBuilder().Played(songs.Take(10).Append(onRiseToo).Select(chart => new RecapPlayBuilder().On(chart)
            .WithoutADate().Build())).Passed(songs.Take(10));

        var slide = new EverybodyBuilder().WithCharts([.. songs, From(MixEnum.Phoenix2, "Brand New"), songs[12] with { Id = Guid.NewGuid(), OriginalMix = MixEnum.Phoenix2 }])
            .With(player).WorkedOut().Recaps.Values.Single().Deck.OlderMixes!;

        Assert.Equal(mixes.Order(), slide.Mixes.Select(mix => mix.Mix).Order());
        Assert.Equal((10, 10, OlderMixesForm.OlderPumps), (slide.Mixes.Count(mix => mix.Songs == 1), slide.Mixes.Sum(mix => mix.Songs), slide.Form()));
        Assert.Null(slide.TwoSongs);
    }

    [Theory]
    [Trait("Verifies", "Y26-002")]
    [Trait("Verifies", "Y26-009")]
    [InlineData(false, 10)]
    [InlineData(true, 12)]
    public void AnOldCollectionOnPhoenixIsNoPartOfTheYearExceptForSomebodyNew(bool isNew, int mixesTold)
    {
        var songs = OlderMixes.CameOutIn.Keys.Where(mix => mix.DisplayOrder() < MixEnum.Phoenix.DisplayOrder()).Take(12)
            .Select(mix => From(mix, $"Song of {mix}")).ToArray();
        var player = new RecapPlayerBuilder().Played(songs.Take(10).Select(chart => new RecapPlayBuilder().On(chart).Build()))
            .Played(songs.Select(chart => new RecapPlayBuilder().On(chart).WithoutADate().Build()), MixEnum.Phoenix);
        if (isNew) player.FirstSeen(Evening).Importing(Evening);

        var deck = DeckOf(player);

        Assert.Equal(mixesTold, deck.OlderMixes!.Mixes.Count(mix => mix.Songs > 0));
        Assert.Equal(isNew ? null : [MixEnum.Phoenix2], deck.Cover?.Mixes);
        Assert.Equal([MixEnum.Phoenix], DeckOf(new RecapPlayerBuilder().Played([new RecapPlayBuilder().On(songs[0]).WithoutADate()], MixEnum.Phoenix)).Cover!.Mixes);
    }

    [Theory]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26-009")]
    [InlineData(0)]
    [InlineData(297)]
    public void ThePairIsTheOldestAndTheNewestSongOfTheDayWhereTheyLieFurthestApartThenClosestTogetherWithRisesSongsLeftOut(int minutesLater)
    {
        var (old, older, middle, newest, onRiseToo) = (From(MixEnum.Zero, "Moonlight"), From(MixEnum.Extra, "Dr. M"), From(MixEnum.Prime, "Allegro"),
            From(MixEnum.Phoenix2, "Nxde"), From(MixEnum.Rise, "Brand New"));
        RecapPlay At(Chart chart, int day, int minute) => new RecapPlayBuilder().On(chart).At(Evening.AddDays(day).AddMinutes(minutesLater + minute));
        var player = new RecapPlayerBuilder().Played([
            At(old, 0, 0), At(onRiseToo, 0, 4), At(newest, 1, 0), At(middle, 1, 2), At(older, 1, 9), At(older, 2, 0), At(onRiseToo, 2, 5), At(newest, 2, 6)
        ]);

        var pair = new EverybodyBuilder().WithCharts(From(MixEnum.Phoenix2, "Brand New")).With(player).WorkedOut().Recaps.Values.Single().Deck.OlderMixes!.TwoSongs!;

        Assert.Equal(new TwoSongsOfADay(new DateOnly(2026, 9, 23), new SongOfAMix(older.Id, MixEnum.Extra), new SongOfAMix(newest.Id, MixEnum.Phoenix2), 6), pair);
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void SomebodyOnRiseAloneIsToldTheMixesRiseHasSongsFrom()
    {
        var songs = OlderMixes.CameOutIn.Keys.Where(mix => mix.DisplayOrder() < MixEnum.Phoenix.DisplayOrder()).Take(12)
            .Select(mix => From(mix, $"Song of {mix}")).ToArray();

        var slide = DeckOf(new RecapPlayerBuilder().Played(songs.Take(11).Select(chart => new RecapPlayBuilder().On(chart).Build()), MixEnum.Rise)
            .Passed(songs.Take(11), mix: MixEnum.Rise)).OlderMixes!;

        Assert.Equal((true, 11, 11), (slide.IsOnRise, slide.Mixes.Count, slide.Mixes.Count(mix => mix.Songs > 0)));
        Assert.Null(DeckOf(new RecapPlayerBuilder().Played(songs.Take(9).Select(chart => new RecapPlayBuilder().On(chart).Build()), MixEnum.Rise)
            .Passed(songs.Take(9), mix: MixEnum.Rise)).OlderMixes);
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void TheirCoOpsTellTheHighestTitleAndHowManyPeopleEachWasFor()
    {
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).Where(name => name.ToString().StartsWith("[CO-OP]")).ToArray();
        Name Title(string rung) => titles.Single(title => title.ToString().EndsWith(rung));
        var coOps = new[] { 2, 2, 3 }.Select((players, i) => new ChartBuilder().WithSongName($"Co-op {i}").WithType(ChartType.CoOp).WithLevel(players)
            .WithPlayerCount(players).Build()).ToArray();

        var withATitle = DeckOf(Playing(9).Passed(coOps).Holding([Title("LV.2"), Title("MASTER"), Title("LV.10")])).CoOps!;

        Assert.Equal(13, withATitle.Rung);
        Assert.Equal([(2, 2), (3, 1)], withATitle.PassedByPlayers.Select(players => (players.Key, players.Value)));
        Assert.Null(DeckOf(Playing(9).Passed(coOps)).CoOps);
        Assert.Null(DeckOf(Playing(9).Passed(Charts(5, 2, ChartType.CoOp))).CoOps!.Rung);
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void EveryRungIsCountedWithTheOnesAboveIt()
    {
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).Where(name => name.ToString().StartsWith("[CO-OP]")).ToArray();
        RecapPlayer Holding(int rungs) => Playing(5).Holding(titles.Take(rungs));

        var shared = new EverybodyBuilder().With(Holding(1), Holding(3), Holding(0), Playing(5).Holding(titles)).WorkedOut().Shared;

        Assert.Equal([3, 2, 2, 1], shared.CoOpTitleHolders.Take(4));
        Assert.Equal((13, 1), (shared.CoOpTitleHolders.Count, shared.CoOpTitleHolders[^1]));
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void TheCoOpsThereAreAreTheOnesFromBeforeTheYearEnded()
    {
        Chart CoOp(int players, DateOnly added) => new ChartBuilder().WithSongName($"For {players} {added}").WithType(ChartType.CoOp)
            .WithLevel(players).WithPlayerCount(players).WithAddedIn("1.05.0", added).Build();
        var (atTheEnd, inJanuary) = (new DateOnly(2026, 12, 23), new DateOnly(2027, 1, 14));

        var shared = new EverybodyBuilder().WithCharts(CoOp(2, atTheEnd), CoOp(2, inJanuary), CoOp(3, atTheEnd), CoOp(5, atTheEnd))
            .With(Playing(5)).WorkedOut().Shared;

        Assert.Equal([(2, 1), (3, 1), (5, 1)], shared.CoOpsByPlayers.Select(players => (players.Key, players.Value)));
    }

    private static RecapPlayer OnRise(params (int Song, int Score, MixEnum Mode)[] scores)
    {
        return scores.Aggregate(new RecapPlayerBuilder(), (player, score) => player.Passed(Songs[score.Song], score.Score, score.Mode)
            .Played(Songs[score.Song], Evening, mix: score.Mode)).Build();
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    [Trait("Verifies", "Y26-012")]
    public void ATopScoreIsOneNobodyHasBeatenWhereThreePeopleHaveAScoreEachModeApart()
    {
        var (rise, arcade) = (MixEnum.Rise, MixEnum.RiseArcade);
        var player = Playing(3).Passed(Songs[0], 990_000, rise).Passed(Songs[1], 980_000, rise).Passed(Songs[2], 1_000_000, arcade)
            .Passed(Songs[3], 970_000, rise).Passed(Songs[4], 960_000, arcade).Played(Songs[0], Evening, mix: rise).Build();
        var others = new[]
        {
            OnRise((0, 990_000, rise), (1, 980_001, rise), (3, 900_000, rise), (4, 999_000, rise)),
            OnRise((0, 900_000, rise), (1, 900_000, rise), (3, 990_000, arcade), (4, 950_000, arcade)), OnRise((4, 940_000, arcade))
        };

        var slide = DeckOf(player, others).Rise!;

        Assert.Equal((5, 1, 2), (slide.PassedCharts, slide.PerfectGames, slide.TopScores));
        Assert.Equal([new TopScore(new ScoreOnRise(Songs[0].Id, rise, 990_000), 2), new TopScore(new ScoreOnRise(Songs[4].Id, arcade, 960_000), 2)],
            slide.HardestTopScores.OrderByDescending(top => top.Score.Score));
        Assert.False(slide.PassedChartsAreToldElsewhere);
        Assert.Null(DeckOf(player with { Scores = Playing(3).Passed(Songs.Take(4), mix: rise).Build().Scores }, others).Rise);
        Assert.True(DeckOf(OnRise((0, 990_000, rise)), others).Rise!.PassedChartsAreToldElsewhere);
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public void FeetAndHandsAreComparedByTheirBetterScores()
    {
        var player = Playing(2).Passed(Songs.Take(6), 900_000).Passed(Songs[0], 990_000, MixEnum.Phoenix)
            .Passed(Songs.Take(6), 950_000, MixEnum.Rise).Passed(Songs[1], 999_000, MixEnum.RiseArcade).Passed(Songs[2], 900_000, MixEnum.Rise)
            .Passed(Songs[3], 1_000_000, MixEnum.Rise).Passed(Songs[3], 500_000).Build();

        var both = DeckOf(player).Rise!.PlayedBothWays!;

        Assert.Equal((6, 1, 4), (both.Charts, both.FeetWon, both.HandsWon));
        Assert.Equal(new FeetAndHands(Songs[1].Id, 900_000, 999_000), both.WidestForTheHands[0]);
        Assert.Equal(new FeetAndHands(Songs[0].Id, 990_000, 950_000), Assert.Single(both.WidestForTheFeet));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    [Trait("Verifies", "Y26FLAG-003")]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "Y26-005")]
    public void WhoTheyKnowComesFirstTheOnesTheyDanceWithMostBeforeTheRest()
    {
        RecapPlayer Under(string flag, int songs, int secondsLater = 1) => new RecapPlayerBuilder().From(flag)
            .Played(Plays(60, i => Songs[i]).InSessionsOf(20, Evening.AddSeconds(songs == 0 ? 90 : secondsLater)).Take(songs == 0 ? 60 : songs)
                .Concat(songs == 0 ? [] : Plays(60 - songs, i => Songs[i]).InSessionsOf(20, Evening.AddDays(40).AddSeconds(5 * songs))))
            .Passed(Songs.Take(60)).Build();
        var player = Under("Peru", 60, 0);
        var (stranger, mate, partner, elsewhere) = (Under("Peru", 50), Under("Peru", 0), Under("Peru", 9), Under("Chile", 12));

        var crew = Guid.NewGuid();
        var recaps = new EverybodyBuilder().With(player, stranger, mate, partner, elsewhere, new RecapPlayerBuilder().From("Peru")
                .Played(Conflict, Evening, mix: MixEnum.Phoenix).Passed(Conflict, mix: MixEnum.Phoenix))
            .WithACommunity(crew, player, mate, partner, elsewhere).WorkedOut().Recaps;
        var deck = recaps[player.Id].Deck.ForSomebodyWhoMayRead([crew]);
        Guid[] Like(Func<RecapSummary, object?> ofThem) => new[] { elsewhere.Id, partner.Id, mate.Id }
            .Where(one => Equals(ofThem(recaps[one].Summary), ofThem(recaps[player.Id].Summary))).ToArray();

        Assert.Equal([partner.Id, mate.Id, stranger.Id], deck.Flag!.Others.Select(one => one.Id));
        Assert.Equal(2, deck.Flag.Known);
        Assert.Equal(Like(summary => summary.Type), deck.Type!.Known);
        Assert.Equal(Like(summary => summary.Year), deck.Year!.Known);
        Assert.InRange(deck.Type.Known.Concat(deck.Year.Known).Count(), 2, 6);
        Assert.All(deck.Flag.Others, one => Assert.NotNull(one.Type));
    }

    [Theory]
    [Trait("Verifies", "Y26FLAG-001")]
    [InlineData(5, 3, 3)]
    [InlineData(5, 2, null)]
    [InlineData(4, 9, null)]
    public void TheWorldsBoardsAreToldFromThreeUpUnderAFlagThatIsRanked(int players, int boards, int? told)
    {
        var others = Enumerable.Range(1, players - 1).Select(_ => Playing(5).From("Peru").Build()).ToArray();

        Assert.Equal(told, DeckOf(Playing(5).From("Peru").OnWorldBoards(Enumerable.Range(0, boards).Select(_ => Guid.NewGuid()).ToArray()), others)
            .Flag!.WorldBoards);
    }
}
