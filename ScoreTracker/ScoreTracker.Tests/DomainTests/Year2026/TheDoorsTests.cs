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

public sealed class TheDoorsTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;
    private static readonly Chart DoTheDance = ChartOf("Do the Dance", 15);
    private static readonly Chart Slam = ChartOf("Slam", 12);
    private static readonly Chart Conflict = ChartOf("Conflict", 13);
    private static readonly Chart Napalm = ChartOf("Napalm", 21, ChartType.Double);
    private static readonly Chart[] Fillers = AMadeUpYear.Charts(300, 9, song: "Filler");

    private static AMadeUpDeck ADeck()
    {
        return new AMadeUpDeck([.. Fillers, DoTheDance, Slam, Conflict]);
    }

    private static T? The<T>(IEnumerable<MoreDoor> doors) where T : MoreDoor
    {
        return doors.OfType<T>().SingleOrDefault()?.LineAlone();
    }

    private static T? TheDoor<T>(RecapPlayerBuilder player, AMadeUpDeck? deck = null, Told? told = null) where T : MoreDoor
    {
        var withASecondDoor = player.Passed(Napalm, 901_000).Placed(Fillers[299], 50);
        return The<T>((deck ?? ADeck()).DoorsOf(withASecondDoor, told));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    public void OneDoorAloneOpensNothing()
    {
        Assert.Empty(ADeck().DoorsOf(new RecapPlayerBuilder().Passed(Napalm)));
        Assert.Equal(2, ADeck().DoorsOf(new RecapPlayerBuilder().Passed(Napalm).Placed(Slam, 44)).Count);
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void TheHardestPassIsTheirBestScoreAtTheTopLevelOnASongThatIsFreeAndLeavesItFree()
    {
        var skybound = ChartOf("Skybound", 21);
        var told = new Told();
        told.Add(ChartOf("Napalm - SHORT CUT -", 3).Song);
        RecapPlayerBuilder Player() => PlayingInSessions([skybound], [skybound], [skybound]).Passed(Napalm, 990_000).Passed(skybound, 940_000);

        var doors = ADeck().DoorsOf(Player(), told);

        Assert.Equal(new MoreDoor.HardestPass(skybound.Id, 940_000), The<MoreDoor.HardestPass>(doors));
        Assert.Equal(new MoreDoor.StuckInYourFeet(skybound.Id, 3), The<MoreDoor.StuckInYourFeet>(doors));
        Assert.Equal(new MoreDoor.HardestPass(Napalm.Id, 990_000), The<MoreDoor.HardestPass>(ADeck().DoorsOf(Player())));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-015")]
    public void TheHardestPassIsToldOnce()
    {
        RecapPlayerBuilder Player() => PlayingInSessions([Slam], [Slam], [Slam]).Placed(Conflict, 30);

        Assert.Null(TheDoor<MoreDoor.HardestPass>(Player(), told: new Told { HasTheirHardestPass = true }));
        Assert.Null(TheDoor<MoreDoor.HardestPass>(Player(),
            ADeck().After(new WhatHappened.TheBreakthrough(ChartType.Double, 19, 21, Napalm.Id, null, null, null))));
        Assert.NotNull(TheDoor<MoreDoor.HardestPass>(Player(),
            ADeck().After(new WhatHappened.TheBreakthrough(ChartType.Single, 16, 18, Napalm.Id, null, null, null))));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void TheSongOfTheMostSessionsCountsWithItsCutsAndGivesWayToTheNextWhenTold()
    {
        var cut = ChartOf("DO THE DANCE - SHORT CUT -", 17);
        RecapPlayerBuilder Player() => PlayingInSessions([DoTheDance, Slam], [cut, cut, cut, Slam], [cut, DoTheDance, Slam], [DoTheDance], [Slam, Slam]);
        var told = new Told();
        told.Add(cut.Song);

        Assert.Equal(new MoreDoor.StuckInYourFeet(DoTheDance.Id, 4), TheDoor<MoreDoor.StuckInYourFeet>(Player()));
        Assert.Equal(new MoreDoor.StuckInYourFeet(Slam.Id, 4), TheDoor<MoreDoor.StuckInYourFeet>(Player(), told: told));
        Assert.Null(TheDoor<MoreDoor.StuckInYourFeet>(PlayingInSessions([Slam], [Slam], [DoTheDance])));
    }

    private static Chart By(string stepArtist, int i, string songArtist = "Doin")
    {
        return new ChartBuilder().WithSongName($"{stepArtist} {i}").WithArtist(songArtist).WithStepArtist(stepArtist).WithLevel(11).Build();
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(10, "EXC")]
    [InlineData(9, "NIMGO")]
    public void AStepArtistTwiceAsOftenAsForEverybodyComesBeforeTheOneOfTheMostSessions(int plays, string blamed)
    {
        var often = Enumerable.Range(0, plays).Select(i => By("EXC", i % 5)).ToArray();
        var everySession = By("NIMGO", 1, "BanYa");
        var everybody = PlayingInSessions(Enumerable.Range(0, 9).Select(_ => Enumerable.Range(0, 20).Select(i => By("NIMGO", i, "BanYa")).ToArray())
            .ToArray());
        var player = PlayingInSessions([.. often.Take(5), everySession], [.. often.Skip(5), everySession],
            [everySession, .. Enumerable.Repeat(everySession, 40)]);

        Assert.Equal(new MoreDoor.BlameAndThankThesePeople(blamed, "BanYa"),
            TheDoor<MoreDoor.BlameAndThankThesePeople>(player, ADeck().Beside(everybody)));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void AnUnknownArtistCountsForNobodyAndAnArtistOnTheCardIsNotThankedAgain()
    {
        RecapPlayerBuilder Player(string stepArtist, string artist = "Doin")
        {
            return PlayingInSessions([By(stepArtist, 1, artist)], [By(stepArtist, 2, artist)], [By("NIMGO", 3, "BanYa")]);
        }

        var told = new Told();
        told.AddArtist("Doin");

        Assert.Equal(new MoreDoor.BlameAndThankThesePeople("NIMGO", "Doin"), TheDoor<MoreDoor.BlameAndThankThesePeople>(Player("Unknown")));
        Assert.Equal(new MoreDoor.BlameAndThankThesePeople("EXC", "BanYa"),
            TheDoor<MoreDoor.BlameAndThankThesePeople>(Player("EXC"), told: told));
        Assert.Equal(new MoreDoor.BlameAndThankThesePeople("EXC", "BanYa"),
            TheDoor<MoreDoor.BlameAndThankThesePeople>(Player("EXC", "Unknown")));
        Assert.Null(TheDoor<MoreDoor.BlameAndThankThesePeople>(PlayingInSessions([Slam], [Conflict])));
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void SomebodyIsBlamedFromThreeSessionsOnAndTheCompanyNever(int sessions, bool isThere)
    {
        var player = PlayingInSessions(Enumerable.Range(0, sessions)
            .Select(i => new[] { By("ANDAMIRO", 1), By(i == 0 ? "EXC & ANDAMIRO" : "ANDAMIRO", 2) }).ToArray());

        Assert.Equal(isThere ? new MoreDoor.BlameAndThankThesePeople("EXC", "Doin") : null, TheDoor<MoreDoor.BlameAndThankThesePeople>(player));
    }

    [Theory]
    [Trait("Verifies", "Y26-015")]
    [InlineData("RiraN", "RiraN ft. Negoto Bunnyla", true)]
    [InlineData("RiraN ft. Negoto Bunnyla", "RiraN", true)]
    [InlineData("Tanchiky", "Tanchiky vs. RiraN", true)]
    [InlineData("Memme", "memme", true)]
    [InlineData("RiraN", "Negoto Bunnyla", false)]
    [InlineData("SHK", "Doin", false)]
    public void AnArtistIsWhoeverACreditNames(string told, string credit, bool isTold)
    {
        var already = new Told();
        already.AddArtist(told);
        var player = PlayingInSessions([By("EXC", 1, credit)], [By("EXC", 2, credit)], [By("EXC", 3, "BanYa")]);

        Assert.Equal(isTold, already.HasArtist(credit));
        Assert.Equal(new MoreDoor.BlameAndThankThesePeople("EXC", isTold ? "BanYa" : credit),
            TheDoor<MoreDoor.BlameAndThankThesePeople>(player, told: already));
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(10, 50, true)]
    [InlineData(9, 50, false)]
    [InlineData(10, 49, false)]
    public void TenRematchesTellWhoOfTheTwoWon(int rematches, int plays, bool isThere)
    {
        RecapPlayerBuilder Player() => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => Fillers[i]).InSessionsOf(50))
            .Passed(Fillers.Take(rematches), 940_000, MixEnum.Phoenix).Passed(Fillers.Take(7), 950_000)
            .Passed(Fillers.Skip(7).Take(rematches - 7), 930_000);

        Assert.Equal(isThere ? new MoreDoor.YouVersusTheOldYou(10, 3, 7) : null, TheDoor<MoreDoor.YouVersusTheOldYou>(Player()));
        Assert.Null(TheDoor<MoreDoor.YouVersusTheOldYou>(Player(), ADeck().After(new WhatHappened.TheUpgrade(20, 12, []))));
        Assert.Null(TheDoor<MoreDoor.YouVersusTheOldYou>(Player(), ADeck().After(new WhatHappened.TheRebuild(20, 12, []))));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void ADancePartnerHasFinishedFiveSongsWithThemAndANightEndsAfterEightHours()
    {
        var at = new[] { 0.0, .1, 7.9, 16.2, 40 };
        RecapPlayerBuilder Finishing(int songs) => new RecapPlayerBuilder().Played(at.Take(songs).Select((hours, i) =>
            new RecapPlayBuilder().On(Fillers[i]).At(Evening.AddHours(hours)).Build()));
        var (partner, other) = (Finishing(5).Build(), Finishing(4).Build());
        AMadeUpDeck Deck() => ADeck().Beside(partner, other);

        Assert.Equal(new MoreDoor.DancePartner(partner.Id, 5, 3), TheDoor<MoreDoor.DancePartner>(Finishing(5), Deck()));
        Assert.Null(TheDoor<MoreDoor.DancePartner>(Finishing(4), Deck()));
        Assert.Null(TheDoor<MoreDoor.DancePartner>(Finishing(5), Deck().Of(PlayerType2026.PartyPlayer, Badge2026.JoinedAtTheBar)));
        var told = new Told();
        told.Badges.Add(Badge2026.EverybodysPlayerTwo);
        Assert.Null(TheDoor<MoreDoor.DancePartner>(Finishing(5), Deck(), told));
        Assert.Contains(partner.Id, new RecapDeck([]) { More = new MoreSlide([new MoreDoor.DancePartner(partner.Id, 5, 3)]) }.EverybodyInIt());
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void AWorldPlaceUpToFiftiethIsToldOnceAndGivesWayToTheNextBest()
    {
        RecapPlayerBuilder Player(int second) => new RecapPlayerBuilder().Passed(Napalm).Passed(Conflict, 990_000)
            .Played(AMadeUpYear.Plays(5, _ => Conflict).InSessionsOf(5)).Placed(Slam, 8).Placed(DoTheDance, second);
        var told = new Told();
        told.Add(Slam.Song);
        MoreDoor.WorldFamous? Famous(RecapPlayerBuilder player, Told known) => The<MoreDoor.WorldFamous>(
            ADeck().Having(Achievement2026.GrandMashter, new Deed { Number = 24 }).DoorsOf(player, known));

        Assert.Equal(new MoreDoor.WorldFamous(8, Slam.Id), Famous(Player(50), new Told()));
        Assert.Equal(new MoreDoor.WorldFamous(50, DoTheDance.Id), Famous(Player(50), told));
        Assert.Null(Famous(Player(51), told));
        Assert.Null(Famous(Player(50), new Told { HasTheirPlaceInTheWorld = true }));
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(61, true)]
    [InlineData(62, false)]
    [InlineData(400, false)]
    public void TheHoursAreToldWhenAnHourIsLeftBesidesTheSongs(int plays, bool isThere)
    {
        var sentInTwoBundles = Enumerable.Range(0, plays)
            .Select(i => new RecapPlayBuilder().On(Fillers[i % 30]).At(Evening.AddHours(i < plays / 2 ? 0 : 3)).Build());

        Assert.Equal(isThere, TheDoor<MoreDoor.WhereTheTimeWent>(new RecapPlayerBuilder().Played(sentInTwoBundles)) != null);
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(30, 12, 6.2, true)]
    [InlineData(29, 13, 6.2, false)]
    [InlineData(30, 13, 6.2, false)]
    [InlineData(30, 12, 5.9, false)]
    public void TheHoursAreToldWhenMostPlaysHaveADate(int dated, int undated, double minutesApart, bool isThere)
    {
        var player = new RecapPlayerBuilder().Played(Enumerable.Range(0, dated + undated).Select(i =>
        {
            var play = new RecapPlayBuilder().On(Fillers[i]).At(Evening.AddMinutes(minutesApart * i));
            return (i < dated ? play : play.WithoutADate()).Build();
        }));

        Assert.Equal(isThere ? new MoreDoor.WhereTheTimeWent(3, 1) : null, TheDoor<MoreDoor.WhereTheTimeWent>(player));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void TheRarestAchievementNotToldYetIsWhatTheyPulledOff()
    {
        var tacoCat = new Deed { Chart = Slam, Score = 998_899 };
        AMadeUpDeck Deck(int holders) => ADeck().Having(Achievement2026.TacoCat, tacoCat, holders)
            .Having(Achievement2026.HowIsThatAPass, new Deed { Chart = Conflict, Number = 91 }, 40);
        MoreDoor.WhatYouPulledOff? PulledOff(AMadeUpDeck deck, Told? told = null) => TheDoor<MoreDoor.WhatYouPulledOff>(new RecapPlayerBuilder(), deck, told);
        var toldAchievement = new Told();
        toldAchievement.Add(Achievement2026.HowIsThatAPass);
        var toldSong = new Told();
        toldSong.Add(Conflict.Song);

        Assert.Equal(new AchievementProof.HowIsThatAPass(Conflict.Id, 91), PulledOff(Deck(160))!.Proof);
        Assert.Equal(new AchievementProof.TacoCat(998_899, Slam.Id), PulledOff(Deck(160), toldAchievement)!.Proof);
        Assert.Equal(new AchievementProof.TacoCat(998_899, Slam.Id), PulledOff(Deck(160), toldSong)!.Proof);
        Assert.Null(PulledOff(Deck(161), toldAchievement));
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    [Trait("Verifies", "Y26-016")]
    public void AFolderToldOnTheCardIsNotToldBehindADoor()
    {
        var folder = new Deed { Folder = new Folder(ChartType.Single, 14), Number = 80, Of = 80 };
        var told = new Told();
        told.Add(Achievement2026.YouKnowPumpItUpDoesntDoLampsRight);

        Assert.Null(TheDoor<MoreDoor.WhatYouPulledOff>(new RecapPlayerBuilder(),
            ADeck().Having(Achievement2026.Completionist, folder, 45), told));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void AnArtistTwoAndAHalfTimesAsOftenOpensADoorNamedAfterTheBadgeForWhoHoldsIt()
    {
        Chart Song(string artist, int i) => new ChartBuilder().WithSongName($"{artist} {i}").WithArtist(artist).Build();
        RecapPlayerBuilder Playing(int doin, int shk, int banYa) => PlayingInSessions([.. Enumerable.Range(0, doin).Select(i => Song("Doin", i)),
            .. Enumerable.Range(0, shk).Select(i => Song("SHK", i)), .. Enumerable.Range(0, banYa).Select(i => Song("BanYa", i))]);
        var everybody = Enumerable.Range(0, 10).Select(_ => Playing(10, 10, 80).Build()).ToArray();
        MoreDoor.MoreThanMost? Fan(int doin, int shk, AMadeUpDeck? deck = null, Told? told = null) =>
            TheDoor<MoreDoor.MoreThanMost>(Playing(doin, shk, 60 - doin - shk), (deck ?? ADeck()).Beside(everybody), told);
        var told = new Told();
        told.AddArtist("Doin");

        var fan = Fan(25, 20)!;
        Assert.Equal(("Doin", false), (fan.Artist, fan.IsFanClubPresident));
        Assert.Equal(25 / 60.0 / (125 / 1060.0), fan.TimesTheUsual, 9);
        Assert.Null(Fan(15, 15));
        Assert.Equal("SHK", Fan(25, 20, told: told)!.Artist);
        Assert.True(ADeck().Holding(Badge2026.FanClubPresident).Beside(everybody).DoorsOf(Playing(25, 20, 15)).OfType<MoreDoor.MoreThanMost>()
            .Single().IsFanClubPresident);
        Assert.Null(Fan(25, 20, ADeck().Of(PlayerType2026.Loyalist, Badge2026.FanClubPresident).Holding(Badge2026.FanClubPresident)));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void OneMissAndNoBadOnTheChartWithTheMostNotes()
    {
        Chart Notes(string song, int notes) => ChartOf(song, 17) with { NoteCount = notes };
        var (long_, longer, longest) = (Notes("Long", 900), Notes("Longer", 1_100), Notes("Longest", 1_300));
        var player = () => new RecapPlayerBuilder().Played(new[]
        {
            new RecapPlayBuilder().On(long_).Judged(bads: 0, misses: 1), new RecapPlayBuilder().On(longer).Judged(bads: 0, misses: 1),
            new RecapPlayBuilder().On(longest).Judged(bads: 1, misses: 1), new RecapPlayBuilder().On(longest).Judged(bads: 0, misses: 1).Failed(),
            new RecapPlayBuilder().On(longest).Judged(bads: 0, misses: 0)
        }.InSessionsOf(5));
        var told = new Told();
        told.Add(longer.Song);

        Assert.Equal(new MoreDoor.OwesYouOne(longer.Id, 1_100), TheDoor<MoreDoor.OwesYouOne>(player()));
        Assert.Equal(new MoreDoor.OwesYouOne(long_.Id, 900), TheDoor<MoreDoor.OwesYouOne>(player(), told: told));
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(5, 5)]
    [InlineData(4, null)]
    public void FiveChartsPassedOnThreeGamesAndNotOnlyTriedOnXx(int passed, int? told)
    {
        var player = Enumerable.Range(0, 9).Aggregate(new RecapPlayerBuilder(), (builder, i) => builder
            .WithAScoreOn(MixEnum.XX, Fillers[i], i >= passed).WithAScoreOn(MixEnum.Prime2, Fillers[i])
            .Passed(Fillers[i]).Passed(Fillers[i], mix: MixEnum.Phoenix));

        Assert.Equal(told, TheDoor<MoreDoor.ThirdCabinetsTheCharm>(player)?.Charts);
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    public void CoOpsLeftOnPhoenixAreToldWhereNothingElseIsAboutTheirCoOps()
    {
        RecapPlayerBuilder Player(int coOps) => new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(coOps, 2, ChartType.CoOp), mix: MixEnum.Phoenix)
            .Passed(Fillers.Take(9), mix: MixEnum.Phoenix);

        Assert.Equal(5, TheDoor<MoreDoor.WhosGotPlayer2>(Player(5))?.CoOpsOnPhoenix);
        Assert.Null(TheDoor<MoreDoor.WhosGotPlayer2>(Player(4)));
        Assert.Null(TheDoor<MoreDoor.WhosGotPlayer2>(Player(5), told: new Told { HasTheirCoOps = true }));
        Assert.Null(TheDoor<MoreDoor.WhosGotPlayer2>(Player(5), ADeck().Of(PlayerType2026.PartyPlayer, Badge2026.WhosGotPlayer2)));
    }

    [Theory]
    [Trait("Verifies", "Y26-016")]
    [InlineData(5, 995_000, true)]
    [InlineData(5, 999_999, true)]
    [InlineData(4, 999_000, false)]
    [InlineData(5, 994_999, false)]
    [InlineData(5, 1_000_000, false)]
    public void AlmostAPerfectGameAfterFivePlaysIsAnyDayNow(int plays, int best, bool isThere)
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, _ => Slam).InSessionsOf(9)).Passed(Slam, best);

        Assert.Equal(isThere ? new MoreDoor.AnyDayNow(Slam.Id, 5) : null, TheDoor<MoreDoor.AnyDayNow>(player));
    }

    [Fact]
    [Trait("Verifies", "Y26-016")]
    [Trait("Verifies", "Y26-017")]
    public void TheDoorsStandInOneOrderAndNoSongIsBehindTwoOfThem()
    {
        var oneMiss = new RecapPlayBuilder().On(Slam).Judged(bads: 0, misses: 1);
        var player = new RecapPlayerBuilder().Played(new[] { oneMiss, new RecapPlayBuilder().On(Slam), new RecapPlayBuilder().On(Slam),
                new RecapPlayBuilder().On(Slam), new RecapPlayBuilder().On(Slam), new RecapPlayBuilder().On(Conflict) }.InSessionsOf(1))
            .Passed(Slam, 999_000).Passed(Napalm).Placed(Slam, 4).Placed(DoTheDance, 31);

        Assert.Equal(["HardestPass", "StuckInYourFeet", "WorldFamous"],
            ADeck().DoorsOf(player).Select(door => door.GetType().Name));
    }
}
