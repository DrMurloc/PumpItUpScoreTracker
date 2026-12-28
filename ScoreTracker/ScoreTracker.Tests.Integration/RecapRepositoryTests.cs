using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Migrations;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.Recaps.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class RecapRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Tuesday = Monday.AddDays(1);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();
    private static readonly Guid PlayerThree = Guid.NewGuid();
    private static readonly Guid Crew = Guid.NewGuid();
    private static readonly Guid Chart = Guid.NewGuid();
    private static readonly TheirPart BestPassesAlone = new(new Dictionary<MixEnum, BestPass[]>
        { [MixEnum.Phoenix2] = [new BestPass(Chart, 950_000)] }, null);

    private readonly SqlServerFixture _fixture;
    private readonly EFRecapRepository _recaps;

    public RecapRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _recaps = new EFRecapRepository(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task Save(DateTimeOffset at, params (Guid UserId, int Plays)[] players)
    {
        return Save("2026", at, players);
    }

    private Task Save(string edition, DateTimeOffset at, params (Guid UserId, int Plays)[] players)
    {
        return Save(edition, at, players.Select(p => new Recap(p.UserId, new RecapSummary(false),
            new RecapDeck(new[]
            {
                new PlainFacts(MixEnum.Phoenix2, p.Plays, 0, 0, 0, 0, 0, new HardestPass(Chart, 21, null), null, null)
            }))).ToArray());
    }

    private Task Save(string edition, DateTimeOffset at, params Recap[] recaps)
    {
        return _recaps.Save(edition, at, recaps.Select(recap => new WorkedOut(recap.UserId, BestPassesAlone, recap, true)).ToArray(),
            CancellationToken.None);
    }

    private async Task<IReadOnlyList<(string Edition, Guid UserId, string Deck, DateTimeOffset WorkedOutAt)>> Kept()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapEntity>().AsNoTracking().ToArrayAsync())
            .Select(r => (r.Edition, r.UserId, r.Deck, r.WorkedOutAt)).OrderBy(r => r.WorkedOutAt).ToArray();
    }

    private static string DeckOf(int plays)
    {
        return $"{{\"facts\":[{{\"mix\":\"Phoenix2\",\"plays\":{plays},\"chartsPassed\":0,\"sessions\":0,\"days\":0,"
               + $"\"hoursInSessions\":0,\"hoursOfSongs\":0,\"hardestPass\":{{\"chartId\":\"{Chart}\",\"level\":21}}}}],\"communities\":[],\"knownFrom\":{{}},\"songsWith\":{{}}}}";
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    [Trait("Verifies", "DECK-027")]
    public async Task APlayersRecapIsReplacedWholeAndOnesThatAreNewAreAdded()
    {
        await Save(Monday, (PlayerOne, 441));
        await Save("winter-2027", Monday.AddMinutes(-1), (PlayerOne, 9));

        await Save(Tuesday, (PlayerOne, 442), (PlayerTwo, 7));

        Assert.Equal(new[]
        {
            ("winter-2027", PlayerOne, DeckOf(9), Monday.AddMinutes(-1)), ("2026", PlayerOne, DeckOf(442), Tuesday),
            ("2026", PlayerTwo, DeckOf(7), Tuesday)
        }.ToHashSet(), (await Kept()).ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-027")]
    public async Task WhoeverIsMarkedAsBehindIsMadeAnewByTheNextStartAndNobodyElseIs()
    {
        await Save(Monday, (PlayerOne, 1), (PlayerTwo, 1));

        await _recaps.MarkAsBehind(PlayerOne, CancellationToken.None);

        var players = await _recaps.GetPlayers("2026", CancellationToken.None);
        Assert.Equal((0, RulesOf2026.MadeBy), (players[PlayerOne].MadeBy, players[PlayerTwo].MadeBy));
        Assert.Equal((Monday, true), (players[PlayerOne].WorkedOutAt, players[PlayerOne].Part != null));
        Assert.False((await _recaps.Get("2026", PlayerOne, CancellationToken.None))!.IsUpToDate);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task ADeletedRecapIsGoneWhole()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));

        await _recaps.Delete("2026", PlayerOne, CancellationToken.None);

        Assert.Equal((PlayerTwo, PlayerTwo), (Assert.Single(await Kept()).UserId, Assert.Single(await Everybody()).Key));
    }

    private Task<IReadOnlyDictionary<Guid, KnownPlayer>> Everybody()
    {
        return _recaps.GetPlayers("2026", CancellationToken.None);
    }

    private Task Save(Guid player, TheirPart? part, Recap? recap = null, bool isCompared = true)
    {
        return _recaps.Save("2026", Tuesday, new[] { new WorkedOut(player, part, recap, isCompared) }, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public async Task WhoseSongArtistFolderOrTitleIsntKeptYetIsDueAgainAndNobodyElseIs()
    {
        var (anthem, collector, neither) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var deck = new RecapDeck(Array.Empty<PlainFacts>());
        await Save("2026", Monday, new Recap(anthem, new RecapSummary(false) { Badges = [Badge2026.MainDancer, Badge2026.TheNationalAnthem] }, deck),
            new Recap(collector, new RecapSummary(false)
            {
                Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.FullDiscography] = new(null, 12, null, null) }
            }, deck),
            new Recap(neither, new RecapSummary(false)
            {
                Badges = [Badge2026.MainDancer],
                Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.ACoolMillion] = new(Chart, null, null, null) }
            }, deck));

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Database.ExecuteSqlRawAsync(RecapsSayWhichSongItWas.Sql);
        }

        var everybody = await Everybody();
        Assert.Equal((false, false, true), (everybody[anthem].IsCompared, everybody[collector].IsCompared, everybody[neither].IsCompared));
        Assert.All(everybody.Values, player => Assert.Equal((RulesOf2026.MadeBy, true), (player.MadeBy, player.Part != null)));
    }

    [Theory]
    [InlineData(24, 24, 24, false)]
    [InlineData(25, 0, 0, true)]
    [InlineData(0, 25, 0, true)]
    [InlineData(0, 0, 25, true)]
    [Trait("Verifies", "Y26-012")]
    public async Task WhoseChartsOnRiseWereCutAt24IsDueAgainAndNobodyElseIs(int topScores, int feetWon, int handsWon, bool isDue)
    {
        var rise = new RiseSlide(130, 0, new ScoreOnRise(Chart, MixEnum.Rise, 912_345))
        {
            TopScores = topScores, PlayedBothWays = new BothWays(feetWon + handsWon, feetWon, handsWon, Array.Empty<FeetAndHands>(), Array.Empty<FeetAndHands>())
        };
        await Save("2026", Monday, new Recap(PlayerOne, new RecapSummary(false), new RecapDeck(Array.Empty<PlainFacts>()) { Rise = rise }),
            new Recap(PlayerTwo, new RecapSummary(false), new RecapDeck(Array.Empty<PlainFacts>())));

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Database.ExecuteSqlRawAsync(RecapsKeepEveryChartOnRise.Sql);
        }

        var everybody = await Everybody();
        Assert.Equal((!isDue, true), (everybody[PlayerOne].IsCompared, everybody[PlayerTwo].IsCompared));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-028")]
    public async Task WhatIsKeptOfEverybodyComesBackWithTheirSummaryAndWithWhatMadeIt()
    {
        var (fromBefore, withoutARecap) = (Guid.NewGuid(), Guid.NewGuid());
        await Save(Monday, (PlayerOne, 441), (fromBefore, 7));
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Set<RecapPartEntity>().Where(p => p.UserId == fromBefore).ExecuteDeleteAsync();
        }

        await Save("winter-2027", Monday, (PlayerThree, 9));
        await Save(withoutARecap, BestPassesAlone, isCompared: false);

        var everybody = await Everybody();

        Assert.Equal(new[] { PlayerOne, fromBefore, withoutARecap }.ToHashSet(), everybody.Keys.ToHashSet());
        Assert.Equal(new BestPass(Chart, 950_000), Assert.Single(everybody[PlayerOne].Part!.BestPasses[MixEnum.Phoenix2]));
        Assert.Equal((Monday, RulesOf2026.MadeBy, true, true),
            (everybody[PlayerOne].WorkedOutAt, everybody[PlayerOne].MadeBy, everybody[PlayerOne].IsCompared, everybody[PlayerOne].Summary != null));
        Assert.Equal((null, null, true), (everybody[fromBefore].Part, everybody[fromBefore].MadeBy, everybody[fromBefore].Summary != null));
        Assert.Equal((Tuesday, false, null), (everybody[withoutARecap].WorkedOutAt, everybody[withoutARecap].IsCompared, everybody[withoutARecap].Summary));
    }

    [Fact]
    [Trait("Verifies", "DECK-028")]
    public async Task APartThatCantBeReadAnyMoreIsDueAndOneThatCouldntBeMadeIsNot()
    {
        await Save(Monday, (PlayerOne, 441));
        await Save(PlayerTwo, null);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            using var written = new MemoryStream();
            await using (var packed = new BrotliStream(written, CompressionLevel.Fastest)) packed.Write("{\"bestPasses\":{},\"year\":{}}"u8);
            await database.Set<RecapPartEntity>().Where(p => p.UserId == PlayerOne).ExecuteUpdateAsync(p => p.SetProperty(row => row.Part, written.ToArray()));
        }

        var known = new KnownPlayers((await Everybody()).ToDictionary(),
            new Dictionary<Guid, DateTimeOffset?> { [PlayerOne] = null, [PlayerTwo] = null });

        Assert.All(known.All.Values, player => Assert.Null(player.Part));
        Assert.Equal(PlayerOne, Assert.Single(known.WhoIsBehind()));
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    [Trait("Verifies", "DECK-007")]
    public async Task WhoShouldHaveNoRecapAnyMoreLosesItAndWhoseCouldntBeWorkedOutKeepsIt()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));

        await Save(PlayerOne, BestPassesAlone);
        await Save(PlayerTwo, null);

        Assert.Equal((PlayerTwo, DeckOf(7), Monday), Assert.Single((await Kept()).Select(r => (r.UserId, r.Deck, r.WorkedOutAt))));
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task WhatEverybodyWasComparedWithGoesAndTheirRecapsStay()
    {
        await Save(Monday, Enumerable.Range(0, EFRecapRepository.PlayersAtOnce + 1).Select(i => (Guid.NewGuid(), i)).ToArray());
        await Save("winter-2027", Monday, (PlayerOne, 9));

        await _recaps.DeleteParts("2026", CancellationToken.None);

        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(("winter-2027", EFRecapRepository.PlayersAtOnce + 2),
            ((await database.Set<RecapPartEntity>().SingleAsync()).Edition, await database.Set<RecapEntity>().CountAsync()));
    }

    [Theory]
    [Trait("Verifies", "DECK-029")]
    [InlineData(true, 0, true)]
    [InlineData(false, 0, false)]
    [InlineData(true, 1, false)]
    public async Task ARecapSaysWhetherItsComparedWithEverybodyAsTheyAreNow(bool isCompared, int releasesSince, bool isUpToDate)
    {
        await Save(PlayerOne, BestPassesAlone, new Recap(PlayerOne, new RecapSummary(false), new RecapDeck(Array.Empty<PlainFacts>())), isCompared);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Set<RecapPartEntity>().ExecuteUpdateAsync(p => p.SetProperty(row => row.MadeBy, RulesOf2026.MadeBy - releasesSince));
        }

        Assert.Equal(isUpToDate, (await _recaps.Get("2026", PlayerOne, CancellationToken.None))!.IsUpToDate);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-013")]
    public async Task WhatEveryDeckSharesIsOneRow()
    {
        await _recaps.SaveShared("2026", Monday, new RecapShared(1_146), CancellationToken.None);
        await _recaps.SaveShared("2026", Tuesday, new RecapShared(1_147)
        {
            BadgeHolders = new Dictionary<Badge2026, int> { [Badge2026.PumpMashter] = 49 },
            AchievementHolders = new Dictionary<Achievement2026, int> { [Achievement2026.TacoCat] = 152 },
            UsualImport = new UsualImport(89, 72, 15)
        }, CancellationToken.None);
        Assert.Equal(new UsualImport(89, 72, 15), (await _recaps.GetShared("2026", CancellationToken.None))!.UsualImport);
        Assert.Null(await _recaps.GetShared("winter-2027", CancellationToken.None));

        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = Assert.Single(await database.Set<RecapEditionEntity>().ToArrayAsync());
        var shared = RecapJson.Read<RecapShared>(row.Shared)!;
        Assert.Equal(("2026", Tuesday, 1_147), (row.Edition, row.WorkedOutAt, shared.Players));
        Assert.Equal((49, 152),
            (shared.BadgeHolders[Badge2026.PumpMashter], shared.AchievementHolders[Achievement2026.TacoCat]));
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task ADeckComesBackAsItWasSaved()
    {
        var saved = new RecapDeck(Array.Empty<PlainFacts>())
        {
            Cover = new CoverSlide(new[] { MixEnum.RiseArcade, MixEnum.Prime2 }, true),
            Goodbye = new GoodbyeSlide(2_853, new LastSong(new DateOnly(2025, 12, 10), Chart)),
            Year = new YearSlide(new WhatHappened.TheGrudgeMatch(Chart, new[] { false, true }),
                new Dictionary<KindOfYear2026, int> { [KindOfYear2026.TheGrudgeMatch] = 53 }, new[] { PlayerTwo }),
            Type = new TypeSlide(PlayerType2026.Regular,
                new[] { new Habit(new BadgeProof.CantItsThursday(new[] { new SetDay(8, 11, DayOfWeek.Saturday) }), .97) },
                new Dictionary<PlayerType2026, int> { [PlayerType2026.Regular] = 64 }, Array.Empty<Guid>()),
            Grudge = new GrudgeSlide(Chart, new[] { false, false, true }),
            Rise = new RiseSlide(69, 1, new ScoreOnRise(Chart, MixEnum.RiseArcade, 812_345))
            {
                PlayedBothWays = new BothWays(8, 4, 3, new[] { new FeetAndHands(Chart, 990_000, 912_000) },
                    Array.Empty<FeetAndHands>()),
                TopScores = 1, HardestTopScores = new[] { new TopScore(new ScoreOnRise(Chart, MixEnum.Rise, 1_000_000), 12) }
            },
            OlderMixes = new OlderMixesSlide(new[] { new SongsOfAMix(MixEnum.FirstDanceFloor, 4), new SongsOfAMix(MixEnum.Zero, 0) })
            {
                TwoSongs = new TwoSongsOfADay(new DateOnly(2026, 8, 1), new SongOfAMix(Chart, MixEnum.FirstDanceFloor),
                    new SongOfAMix(Chart, MixEnum.Phoenix2), 12)
            },
            CoOps = new CoOpSlide(new Dictionary<int, int> { [2] = 10, [5] = 1 }) { Rung = 1, Rating = 1_273.4 },
            Flag = new FlagSlide("Chile", new[] { new Somebody(PlayerThree, PlayerType2026.Grinder) }, 1) { WorldBoards = 12 },
            Communities = new[] { new CommunitySlide(Crew, new[] { new Somebody(PlayerThree, null) }, 2) { PlayersOnRise = 1 } },
            Card = new CardSlide(new Proof[]
            {
                new PlainProof.PlaceInTheWorld(1, Chart), new AchievementProof.HandHolders(Chart), new PlainProof.OwesYouOne(Chart, 848) { Mix = MixEnum.RiseArcade }
            }),
            Hello = new HelloSlide(813, true),
            NameGotHereFirst = new NameGotHereFirstSlide(new[] { new WeekOnTheBoards(new DateOnly(2026, 9, 14), 39) }) { BestPlace = 7, ChartOfTheBestPlace = Chart },
            Brought = new BroughtSlide(MixEnum.Phoenix2, 1)
            {
                Plays = 1, Since = new DateOnly(2026, 9, 21), IsUndefeated = true, ChartsByName = new[] { new ScoreOnAMix(MixEnum.Phoenix2, Chart, 931_000) }
            },
            Ahead = new AheadSlide(24, new ScoreOnAMix(MixEnum.Phoenix2, Chart, 931_000), true),
            HardestPass = new ScoreOnAMix(MixEnum.Rise, Chart, 984_849), Next = WhatComesNext.KeepTheWatcherOpen,
            KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [Crew] = new[] { PlayerThree } }, SongsWith = new Dictionary<Guid, int> { [PlayerThree] = 31 },
            Numbers = new NumbersSlide(new[] { new MixInNumbers(MixEnum.Phoenix2, 442, 452_671, 817), new MixInNumbers(MixEnum.XX, 4, 0, 8) }, true)
            {
                PercentOfPlayersWithFewerSteps = 66, Judged = new JudgedPlays(430, 473_212, 16_510, 8_316, 3_437, 5_923),
                LongestCombo = new LongestCombo(2_606, MixEnum.Phoenix2, Chart), Passes = 435,
                Grades = new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.SSSPlus] = 90, [PhoenixLetterGrade.F] = 1 }, PlatesOf = MixEnum.Rise,
                Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.PerfectGame] = 9 },
                Time = new TimeInNumbers(494, 38, 41)
                {
                    MinutesAtTheArcade = 3_833, LongestSession = new SessionInNumbers(403, 32, 27_883),
                    DayWithTheMostSteps = new DayInNumbers(new DateOnly(2026, 8, 6), 34_460), Months = new[] { new MonthInNumbers(7, 53) }
                },
                Levels = new Dictionary<ChartType, IReadOnlyDictionary<int, int>> { [ChartType.HalfDouble] = new Dictionary<int, int> { [21] = 95 } },
                Points = 4_315_347_343
            }
        };
        await Save("2026", Monday, new Recap(PlayerOne, new RecapSummary(false), saved));
        await Save("winter-2027", Monday, (PlayerOne, 9));

        var read = await _recaps.Get("2026", PlayerOne, CancellationToken.None);

        Assert.NotNull(read);
        Assert.Equal(Monday, read.WorkedOutAt);
        Assert.Equal(saved.Cover.Mixes, read.Deck.Cover!.Mixes);
        Assert.True(read.Deck.Cover.IsOnKeyboard);
        Assert.Equal(saved.Goodbye, read.Deck.Goodbye);
        Assert.Equal(new[] { false, true }, Assert.IsType<WhatHappened.TheGrudgeMatch>(read.Deck.Year!.What).Passes);
        Assert.Equal(53, read.Deck.Year.Players[KindOfYear2026.TheGrudgeMatch]);
        Assert.Equal(new[] { PlayerThree, PlayerTwo, PlayerThree, PlayerThree }, read.Deck.EverybodyInIt());
        Assert.Equal((PlayerThree, 31), (Assert.Single(read.Deck.KnownFrom[Crew]), read.Deck.SongsWith[PlayerThree]));
        Assert.Equal(new SetDay(8, 11, DayOfWeek.Saturday),
            Assert.Single(Assert.IsType<BadgeProof.CantItsThursday>(Assert.Single(read.Deck.Type!.Habits).Proof).Days));
        Assert.Equal(saved.Grudge.Passes, read.Deck.Grudge!.Passes);
        Assert.Equal((saved.Rise.Hardest, saved.Rise.HardestTopScores[0]), (read.Deck.Rise!.Hardest, read.Deck.Rise.HardestTopScores[0]));
        Assert.Equal(saved.Rise.PlayedBothWays.WidestForTheFeet, read.Deck.Rise.HandsAgainstFeet()!.WidestForTheFeet);
        Assert.Equal(new[] { MixEnum.Zero }, read.Deck.OlderMixes!.Missing());
        Assert.Equal(saved.OlderMixes.TwoSongs, read.Deck.OlderMixes.TwoSongs);
        Assert.Equal((11, 1, 1_273.4), (read.Deck.CoOps!.Passed(), read.Deck.CoOps.Rung, read.Deck.CoOps.Rating));
        Assert.Equal(("Chile", 1, 12), (read.Deck.Flag!.Country, read.Deck.Flag.Known, read.Deck.Flag.WorldBoards));
        Assert.Equal(saved.Flag.Others, read.Deck.Flag.Others);
        Assert.Equal((Crew, 2, 1), (Assert.Single(read.Deck.Communities).CommunityId, read.Deck.Community!.Players, read.Deck.Community.PlayersOnRise));
        Assert.Equal(saved.Card.Proofs, read.Deck.Card!.Proofs);
        Assert.Equal((saved.Hello, saved.Ahead, saved.HardestPass, saved.Next), (read.Deck.Hello, read.Deck.Ahead, read.Deck.HardestPass, read.Deck.Next));
        Assert.Equal((7, Chart), (read.Deck.NameGotHereFirst!.BestPlace, read.Deck.NameGotHereFirst.ChartOfTheBestPlace));
        Assert.Equal(saved.NameGotHereFirst.Weeks, read.Deck.NameGotHereFirst.Weeks);
        Assert.Equal((saved.Brought.Plays, saved.Brought.Since, true), (read.Deck.Brought!.Plays, read.Deck.Brought.Since, read.Deck.Brought.IsUndefeated));
        Assert.Equal(saved.Brought.ChartsByName, read.Deck.Brought.ChartsByName);
        var numbers = read.Deck.Numbers!;
        Assert.Equal(saved.Numbers.Mixes, numbers.Mixes);
        Assert.Equal((true, 66, saved.Numbers.Judged, saved.Numbers.LongestCombo, 435),
            (numbers.IsOnKeyboard, numbers.PercentOfPlayersWithFewerSteps, numbers.Judged, numbers.LongestCombo, numbers.Passes));
        Assert.Equal((90, 9, MixEnum.Rise, 95, 4_315_347_343), (numbers.Grades[PhoenixLetterGrade.SSSPlus], numbers.Plates[PhoenixPlate.PerfectGame],
            numbers.PlatesOf, numbers.Levels[ChartType.HalfDouble][21], numbers.Points));
        Assert.Equal((494, 41, 38, 3_833, saved.Numbers.Time.LongestSession, saved.Numbers.Time.DayWithTheMostSteps),
            (numbers.Time!.Plays, numbers.Time.Sessions, numbers.Time.Days, numbers.Time.MinutesAtTheArcade, numbers.Time.LongestSession, numbers.Time.DayWithTheMostSteps));
        Assert.Equal(saved.Numbers.Time.Months, numbers.Time.Months);
        Assert.Null(await _recaps.Get("2026", PlayerTwo, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-007")]
    public async Task ADeckComesWithWhatEveryDeckOfItsRecapShares()
    {
        await Save(Monday, (PlayerOne, 441));
        await Save("winter-2027", Monday, (PlayerOne, 9));
        await _recaps.SaveShared("2026", Monday, new RecapShared(1_146)
        {
            PlayersOnPhoenix2 = 718, PlayersOnRise = 28, CoOpTitleHolders = new[] { 128, 61 },
            CoOpsByPlayers = new Dictionary<int, int> { [2] = 115, [5] = 1 },
            Flags = new GroupBoards<string>(21, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<string>>>
            {
                [GroupBoard2026.KPop] = new[] { new Standing<string>("Korea", 1, .31), new Standing<string>("Chile", 2, .28) }
            }) { EveryGroupIsTopThreeAtSomething = true },
            Communities = new GroupBoards<Guid>(27, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<Guid>>>
            {
                [GroupBoard2026.Songs] = new[] { new Standing<Guid>(Crew, 1, 80.5) }
            })
        }, CancellationToken.None);

        var shared = (await _recaps.Get("2026", PlayerOne, CancellationToken.None))!.Shared;

        Assert.Equal((1_146, 718, 28), (shared.Players, shared.PlayersOnPhoenix2, shared.PlayersOnRise));
        Assert.Equal((61, 115), (shared.CoOpTitleHolders[1], shared.CoOpsByPlayers[2]));
        Assert.Equal((21, true), (shared.Flags.Groups, shared.Flags.EveryGroupIsTopThreeAtSomething));
        Assert.Equal(new Standing<string>("Chile", 2, .28), shared.Flags.PlaceOf("Chile", GroupBoard2026.KPop));
        Assert.Equal(new Standing<Guid>(Crew, 1, 80.5), shared.Communities.PlaceOf(Crew, GroupBoard2026.Songs));
        Assert.Equal(0, (await _recaps.Get("winter-2027", PlayerOne, CancellationToken.None))!.Shared.Players);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public async Task SummariesAreReadForWhoIsAskedForInThatRecapAlone()
    {
        await Save("2026", Monday, new[] { PlayerOne, PlayerTwo, PlayerThree }.Select((player, i) =>
            new Recap(player, new RecapSummary(false)
            {
                Type = (PlayerType2026)i, Year = KindOfYear2026.TheMarathon, Badges = new[] { Badge2026.PumpMashter },
                Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.AnyDayNow] = new(Chart, 14, null, 996_020) }
            }, new RecapDeck(Array.Empty<PlainFacts>()))).ToArray());
        await Save("winter-2027", Monday, (PlayerTwo, 9));

        var read = await _recaps.GetSummaries("2026", new[] { PlayerTwo, PlayerThree, Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(new[] { PlayerTwo, PlayerThree }.ToHashSet(), read.Keys.ToHashSet());
        Assert.Equal(((PlayerType2026)1, KindOfYear2026.TheMarathon), (read[PlayerTwo].Type, read[PlayerTwo].Year));
        Assert.Equal(new Story(Achievement2026.AnyDayNow, Chart, new Achieved(Chart, 14, null, 996_020)),
            Assert.Single(read[PlayerTwo].Stories()));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public async Task ASummaryThatCantBeReadAnyMoreCountsAsNoneAndStopsNobodyElses()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 12));
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Set<RecapEntity>().Where(r => r.UserId == PlayerOne)
                .ExecuteUpdateAsync(r => r.SetProperty(row => row.Summary, "{\"type\":\"Stargazer\"}"));
        }

        Assert.Equal(PlayerTwo, Assert.Single(await _recaps.GetSummaries("2026", null, CancellationToken.None)).Key);
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task ADeckSavedBeforeASlideExistedStillOpens()
    {
        await Save(Monday, (PlayerOne, 441));

        var read = await _recaps.Get("2026", PlayerOne, CancellationToken.None);

        Assert.Equal(441, Assert.Single(read!.Deck.Facts).Plays);
        Assert.Equal(0, read.Shared.Players);
        Assert.Null(read.Deck.Cover);
        Assert.Null(read.Deck.Card);
        Assert.Empty(read.Deck.EverybodyInIt());
    }

    [Fact]
    [Trait("Verifies", "DECK-029")]
    public async Task WhatAPageReadsLeavesTheOthersPartsWhereTheyAre()
    {
        await Save(Monday, (PlayerOne, 441));
        var watch = new ReadWatch();
        var recaps = new EFRecapRepository(watch.On(_fixture));

        await recaps.Get("2026", PlayerOne, CancellationToken.None);
        await recaps.GetShared("2026", CancellationToken.None);
        await recaps.GetSummaries("2026", null, CancellationToken.None);

        Assert.Equal(3, watch.Reads.Count);
        Assert.DoesNotContain(watch.Reads, read => read.Sql.Contains("[Part]", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "PURGE-004")]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgedAccountHasNoRecapLeft()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));
        await Save("winter-2027", Monday, (PlayerOne, 9));

        await new EFAccountPurgeRepository(_fixture.DbContextFactory).DeleteAllForUser(PlayerOne);

        Assert.Equal((PlayerTwo, PlayerTwo), (Assert.Single(await Kept()).UserId, Assert.Single(await Everybody()).Key));
    }
}
