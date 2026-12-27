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
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class BehindTheDoorsTests
{
    private static readonly Chart Napalm = ChartOf("Napalm", 21, ChartType.Double);
    private static readonly Chart Slam = ChartOf("Slam", 12);
    private static readonly Chart[] Fillers = Charts(60, 9, song: "Filler");

    private static T Behind<T>(RecapPlayerBuilder player, AMadeUpDeck? deck = null) where T : MoreDoor
    {
        var withASecondDoor = player.Passed(Napalm, 901_000).Placed(Fillers[59], 50);
        return (deck ?? new AMadeUpDeck(Fillers)).DoorsOf(withASecondDoor).OfType<T>().Single();
    }

    private static Chart By(string stepArtist, string songArtist, int i = 1)
    {
        return new ChartBuilder().WithSongName($"{stepArtist} {songArtist} {i}").WithArtist(songArtist).WithStepArtist(stepArtist).WithLevel(11).Build();
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void BesideTheHardestPassStandsTheHardestOfTheOtherType()
    {
        var player = new RecapPlayerBuilder().Passed(ChartOf("Conflict", 20), 950_000).Passed(ChartOf("Vook", 19), 999_000);
        var vanish = ChartOf("Vanish", 20);

        Assert.Equal(new ScoreOnAChart(vanish.Id, 960_000), Behind<MoreDoor.HardestPass>(player.Passed(vanish, 960_000)).OfTheOtherType);
        Assert.Null(Behind<MoreDoor.HardestPass>(new RecapPlayerBuilder()).OfTheOtherType);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void BehindASongStuckInTheirFeetStandWhatElseTheyCameBackToAndTheUsual()
    {
        var (cut, bee, vook, dance, final, once) = (ChartOf("Slam - SHORT CUT -", 15), ChartOf("Bee", 14), ChartOf("Vook", 14),
            ChartOf("Do the Dance", 9), ChartOf("Final Audition", 9), ChartOf("Once", 9));
        var door = Behind<MoreDoor.StuckInYourFeet>(PlayingInSessions([Slam, bee, vook, dance, final], [cut, cut, bee, vook, dance, final],
            [Slam, bee, vook, once, ChartOf("Witch Doctor", 9)], [cut, bee, vook, ChartOf("Witch Doctor", 8)], [Slam]));

        Assert.Equal((Slam.Id, 5), (door.ChartOfTheSongId, door.Sessions));
        Assert.Equal([(bee.Id, 4), (vook.Id, 4), (dance.Id, 2), (final.Id, 2)], door.OtherSongs.Select(song => (song.ChartId, song.Sessions)));
        Assert.Equal([(bee.Id, 4), (vook.Id, 4), (Slam.Id, 3), (dance.Id, 2), (final.Id, 2)], door.Charts.Select(chart => (chart.ChartId, chart.Sessions)));
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26-020")]
    public void EachMonthOfTheYearHasTheSongPlayedTheMostWithNewYearsEveInItAndJanuaryIsNone()
    {
        var (july, august, newYearsEve, january) = (new DateTimeOffset(2026, 7, 20, 19, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 8, 3, 19, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 1, 2, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 9, 19, 0, 0, TimeSpan.Zero));
        var (bee, vook) = (ChartOf("Bee", 14), ChartOf("Vook", 14));
        RecapPlay[] Evening(DateTimeOffset at, params Chart[] charts) => charts.Select(chart => new RecapPlayBuilder().On(chart)).InSessionsOf(9, at);

        var door = Behind<MoreDoor.StuckInYourFeet>(new RecapPlayerBuilder().Played(Evening(july, Slam, bee, bee)).Played(Evening(august, Slam, vook))
            .Played(Evening(newYearsEve, vook)).Played(Evening(january, Slam, Slam, Slam)));

        Assert.Equal([new SongOfAMonth(7, bee.Id), new SongOfAMonth(8, Slam.Id), new SongOfAMonth(12, vook.Id)], door.Months);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void WhoeverStandsOutGetsAStairOfTheirOwnBesideTheFiveOfTheMostSessions()
    {
        string[] usual = ["CONRAD", "FEFEMZ", "NIMGO", "OSING", "SUNNY", "WINDFORCE"];
        var often = Enumerable.Range(0, 10).Select(i => By("EXC", "Doin", i)).ToArray();
        var everybody = PlayingInSessions(Enumerable.Range(0, 9).Select(_ => usual.Select(name => By(name, "BanYa")).ToArray()).ToArray());
        var player = PlayingInSessions([.. usual.Select(name => By(name, "BanYa")), .. often], [.. usual.Take(5).Select(name => By(name, "SHK"))],
            [By("CONRAD", "SHK"), .. Fillers.Take(30)]);

        var door = Behind<MoreDoor.BlameAndThankThesePeople>(player, new AMadeUpDeck(Fillers).Beside(everybody));

        Assert.Equal(("EXC", "SHK", 3), (door.StepArtist, door.SongArtist, door.Sessions));
        Assert.True(door.TimesTheUsual > 2);
        Assert.Equal([("CONRAD", 3), ("FEFEMZ", 2), ("NIMGO", 2), ("OSING", 2), ("SUNNY", 2), ("EXC", 1)],
            door.StepArtists.Select(artist => (artist.Artist, artist.Sessions)));
        Assert.Equal(new ArtistInSessions("SHK", 2), door.SongArtists[0]);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void WhoMadeAChartOrASongIsCountedHoweverTheyAreCredited()
    {
        var door = Behind<MoreDoor.BlameAndThankThesePeople>(PlayingInSessions([By("BPM", "DASU")], [By("HP & BPM", "DASU")], [By("BPM & EHNE", "Dasu")],
            [By("BPM", "Cashew & D_AAN"), By("BPM", "Cashew & D_AAN", 2)]));

        Assert.Equal([new ArtistInSessions("BPM", 4), new ArtistInSessions("EHNE", 1), new ArtistInSessions("HP", 1)], door.StepArtists);
        Assert.Equal([new ArtistInSessions("DASU", 3), new ArtistInSessions("Cashew", 1), new ArtistInSessions("D_AAN", 1)], door.SongArtists);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void ACreditOfTwoOnTheDoorHasARowOfItsOwnBesideEachOfThem()
    {
        var door = Behind<MoreDoor.BlameAndThankThesePeople>(PlayingInSessions([By("EXC", "Cashew & D_AAN")], [By("EXC", "Cashew & D_AAN")],
            [By("EXC", "Cashew")]));

        Assert.Equal([new ArtistInSessions("EXC", 3)], door.StepArtists);
        Assert.Equal([new ArtistInSessions("Cashew", 3), new ArtistInSessions("Cashew & D_AAN", 2), new ArtistInSessions("D_AAN", 2)], door.SongArtists);
    }

    [Theory]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26-020")]
    [InlineData(0)]
    [InlineData(295)]
    public void EachSongOfTheirLifeHasItsPlaysAndItsDaysAlsoOnEveningsOverMidnightInUtc(int minutesLater)
    {
        var vook = ChartOf("Vook", 14);
        var player = new RecapPlayerBuilder().Played(Enumerable.Range(0, 10).SelectMany(day => (day switch
        {
            0 or 2 => new[] { new RecapPlayBuilder().On(vook) },
            1 => [new RecapPlayBuilder().On(vook).Failed(), new RecapPlayBuilder().On(vook)],
            4 => [new RecapPlayBuilder().On(Slam), new RecapPlayBuilder().On(Slam), new RecapPlayBuilder().On(Slam)],
            _ => [new RecapPlayBuilder().On(ChartOf("Bee", 14))]
        }).InSessionsOf(9, AMondayEvening.AddDays(day).AddMinutes(minutesLater))));
        var day = DateOnly.FromDateTime(AMondayEvening.Date);

        Assert.Equal(
        [
            new SongInYourLife(PartInYourLife.TheEx, vook.Id) { Plays = 4, Passes = 3, Sessions = 3, FirstDay = day, LastDay = day.AddDays(2) },
            new SongInYourLife(PartInYourLife.TheFling, Slam.Id) { Plays = 3, Passes = 3, Sessions = 1, FirstDay = day.AddDays(4), LastDay = day.AddDays(4) }
        ], Behind<MoreDoor.YourLoveLife>(player).Songs);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void TheOldScoresBeatenByTheMostAndTheOnesFurthestAboveAreTold()
    {
        var player = new RecapPlayerBuilder().Played(Plays(50, i => Fillers[i]).InSessionsOf(50)).Passed(Fillers.Take(12), 940_000, MixEnum.Phoenix);
        foreach (var (chart, i) in Fillers.Take(12).Select((chart, i) => (chart, i))) player.Passed(chart, 935_000 + i * 1_000);

        var door = Behind<MoreDoor.YouVersusTheOldYou>(player);

        Assert.Equal((11, 5, 6), (door.Charts, door.WonByTheOldYou, door.WonByTheNewYou));
        Assert.Equal([(Fillers[11].Id, 940_000, 946_000), (Fillers[10].Id, 940_000, 945_000), (Fillers[9].Id, 940_000, 944_000), (Fillers[8].Id, 940_000, 943_000)],
            door.BeatenByTheMost.Select(chart => (chart.ChartId, chart.Then!.Value, chart.Now!.Value)));
        Assert.Equal([935_000, 936_000, 937_000], door.StillStanding.Select(chart => chart.Now!.Value));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void WhoDancedBetterCountsWhereBothPlayedTheSameChart()
    {
        var easier = Fillers.Take(7).Select(chart => new ChartBuilder().WithSongName(chart.Song.Name).WithLevel(5).Build()).ToArray();
        RecapPlayerBuilder Finishing(Func<int, (Chart Chart, int? Score)> play) => new RecapPlayerBuilder().Played(Enumerable.Range(0, 7).Select(i =>
            play(i) is { Score: { } score } told
                ? new RecapPlayBuilder().On(told.Chart).Scoring(score).At(AMondayEvening.AddMinutes(4 * i)).Build()
                : new RecapPlayBuilder().On(play(i).Chart).WithNoScore().At(AMondayEvening.AddMinutes(4 * i)).Build()));
        var partner = Finishing(i => (i == 5 ? easier[i] : Fillers[i], i == 6 ? null : 950_000)).Build();

        var door = Behind<MoreDoor.DancePartner>(Finishing(i => (Fillers[i], new[] { 960_000, 970_000, 940_000, 950_000, 990_000, 999_000, 999_000 }[i])),
            new AMadeUpDeck([.. Fillers, .. easier]).Beside(partner));

        Assert.Equal((partner.Id, 7, 1), (door.PersonId, door.Songs, door.Nights));
        Assert.Equal((6, 3, 1), (door.OnTheSameChart, door.WonByYou, door.WonByThem));
        Assert.Equal(Fillers.Take(6).Select(chart => chart.Id), door.ChartsOfTheSongs);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void TheHoursAreDrawnToTheMinute()
    {
        var door = Behind<MoreDoor.WhereTheTimeWent>(new RecapPlayerBuilder().Played(Enumerable.Range(0, 30)
            .Select(i => new RecapPlayBuilder().On(Fillers[i]).At(AMondayEvening.AddMinutes(6.2 * i)).Build())));

        Assert.Equal((3, 1), (door.HoursAtTheArcade, door.HoursOfSongs));
        Assert.InRange(door.MinutesAtTheArcade, 175, 190);
        Assert.InRange(door.MinutesOfSongs, 45, 75);
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-023")]
    public void ASongThatBrokeOffIsOnOnlyAsFarAsItGotHereAndInTheYearInNumbers()
    {
        var plays = Enumerable.Range(0, 60).Select(i => new RecapPlayBuilder().On(Fillers[i % 7]).At(AMondayEvening.AddMinutes(4 * i)))
            .Select((play, i) => (i % 2 == 0 ? play.Judged(1_000, 0, 0, 0, 0) : play.Judged(250, 0, 0, 0, 0).CutShort()).Build()).ToArray();

        Assert.Equal(75, Behind<MoreDoor.WhereTheTimeWent>(new RecapPlayerBuilder().Played(plays)).MinutesOfSongs);
        Assert.Equal(75, DeckOf(new RecapPlayerBuilder().Played(plays)).Numbers!.Minutes());
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void AFavoriteArtistComesWithTheirPlaysAndThreeSongs()
    {
        Chart[] Songs(string artist, int count) => Enumerable.Range(0, count).Select(i =>
            new ChartBuilder().WithSongName($"{artist} {i}").WithArtist(artist).Build()).ToArray();
        var (doins, banYas) = (Songs("Doin", 12), Songs("BanYa", 60));
        Chart[] Evening(int doin, int banYa) => [.. doins.Take(doin), .. banYas.Take(banYa)];
        var everybody = Enumerable.Range(0, 9).Select(_ => PlayingInSessions(Evening(2, 60)).Build()).ToArray();

        var door = Behind<MoreDoor.MoreThanMost>(PlayingInSessions([.. Evening(12, 10), doins[0], doins[0]], Evening(4, 10), Evening(1, 13)),
            new AMadeUpDeck(Fillers).Beside(everybody));

        Assert.Equal(("Doin", 19), (door.Artist, door.Plays));
        Assert.Equal([(doins[0].Id, 3), (doins[1].Id, 2), (doins[2].Id, 2)], door.Songs.Select(song => (song.ChartId, song.Sessions)));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void TheOtherDoorsBringTheScoresTheirPagesShow()
    {
        var oneMiss = new RecapPlayBuilder().On(Slam).Scoring(987_000).Judged(bads: 0, misses: 1);
        var coOps = new[] { 2, 2, 3 }.Select((players, i) => new ChartBuilder().WithSongName($"Co-op {i}").WithType(ChartType.CoOp).WithLevel(players).Build()).ToArray();
        var threeTimes = Fillers.Take(6).Aggregate(new RecapPlayerBuilder(), (builder, chart) => builder.WithAScoreOn(MixEnum.XX, chart)
            .Passed(chart, 910_000, MixEnum.Phoenix)).Passed(Fillers.Take(5), 920_000).Passed(Fillers[5], 990_000);

        Assert.Equal(987_000, Behind<MoreDoor.OwesYouOne>(new RecapPlayerBuilder().Played([oneMiss])).Score);
        Assert.Equal(new ThenAndNow(Fillers[5].Id, 910_000, 990_000), Behind<MoreDoor.ThirdCabinetsTheCharm>(threeTimes).Best[0]);
        Assert.Equal(5, Behind<MoreDoor.ThirdCabinetsTheCharm>(threeTimes).Best.Count);
        Assert.Equal(new Dictionary<int, int> { [2] = 2, [3] = 1 }, Behind<MoreDoor.WhosGotPlayer2>(new RecapPlayerBuilder()
            .Passed(Charts(5, 2, ChartType.CoOp), mix: MixEnum.Phoenix).Passed(coOps)).PassedOnPhoenix2ByPlayers);
        Assert.Equal(996_100, Behind<MoreDoor.AnyDayNow>(new RecapPlayerBuilder().Played(Plays(5, _ => Slam).InSessionsOf(9)).Passed(Slam, 996_100)).Best);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-011")]
    public void WhoSharesAFirstPlaceIsWhoStoodThereInItsLastWeek()
    {
        var (september, october) = (AMondayEvening, AMondayEvening.AddDays(14));
        RecapPlayerBuilder Sharing(params DateTimeOffset[] weeks) => new RecapPlayerBuilder().Played(Plays(9, i => Fillers[i]).InSessionsOf(9)).InFirst(Slam, 4, weeks);
        var (then, now) = (Sharing(september).Build(), Sharing(september, october).Build());
        var player = new RecapPlayerBuilder().Played(Plays(60, i => Fillers[i]).InSessionsOf(20)).Placed(Fillers[0], 7).Placed(Fillers[1], 2)
            .InFirst(Slam, 4, september, october).Passed(Slam).OnWorldBoards(Slam.Id, Fillers[0].Id).OnMoreWorldBoardsBefore(3);

        var world = DeckOf(player, then, now).InTheWorld!;

        Assert.Equal([new PlaceOnAChart(1, Slam.Id), new PlaceOnAChart(2, Fillers[1].Id), new PlaceOnAChart(7, Fillers[0].Id)], world.Places);
        Assert.Equal((3, 5, 2), (world.OthersInFirst, world.Boards, world.BoardsStillThere));
        Assert.Equal([now.Id], world.InFirstToo);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "Y26-022")]
    public void TheWholeSetKeepsWhatTheyDidAndASecondAccountIsCountedInPlaceOfTheFirst()
    {
        var first = new RecapPlayerBuilder().Played(Plays(9, i => Fillers[i]).InSessionsOf(9)).Build();
        RecapPlayerBuilder Second() => new RecapPlayerBuilder().Played(Plays(9, i => Fillers[i]).InSessionsOf(9)).Passed(Slam, 1_000_000);

        var own = DeckOf(Second(), first).TheWholeSet!;
        var second = DeckOf(Second().AsSecondAccountOf(first.Id), first).TheWholeSet!;

        Assert.Contains(new AchievementProof.ACoolMillion(Slam.Id), own.WhatYouDid);
        Assert.Null(own.HoldersWithYou);
        Assert.Equal((1, 1), (second.HoldersWithYou!.OfAchievements[Achievement2026.ACoolMillion], second.HoldersWithYou.PlayersOnPhoenix2));
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void EverybodyFromACommunityOfTheirsIsKnownTheClosestFirst()
    {
        RecapPlayer Playing(int songs) => new RecapPlayerBuilder().Played(Plays(songs, i => Fillers[i]).InSessionsOf(9)).Build();
        var (player, far, close, stranger) = (Playing(9), new RecapPlayerBuilder().Played(Fillers[50], AMondayEvening.AddDays(9)).Build(), Playing(5), Playing(9));

        var deck = new EverybodyBuilder().With(player, far, close, stranger).WithACommunityOf(player, far, close).WorkedOut().Recaps[player.Id].Deck;

        Assert.Equal([close.Id, far.Id], deck.Known);
        Assert.Equal(deck.Known.ToHashSet(), Assert.Single(deck.KnownFrom).Value.ToHashSet());
        Assert.Subset(deck.EverybodyInIt().ToHashSet(), deck.Known.ToHashSet());
    }
}
