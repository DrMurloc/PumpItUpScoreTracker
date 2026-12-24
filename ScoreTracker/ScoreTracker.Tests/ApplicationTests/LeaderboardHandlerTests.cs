using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Rivals.Application;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LeaderboardHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    private static readonly Name Crew = Name.From("Example Crew");

    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<ICommunityReader> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IPlayerNumberRepository> _numbers = new();
    private readonly Mock<ILeaderboardMondayRepository> _mondays = new();
    private readonly Mock<IChallengeEntryReader> _entries = new();
    private readonly Mock<IPlayerStatsReader> _ratings = new();
    private readonly Mock<IRivalRepository> _rivals = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IUserReader> _users = new();

    private readonly List<User> _players = new();
    private readonly List<PlayerStatsRecord> _rows = new();
    private readonly List<LegacyScoreTotals> _legacy = new();
    private readonly Dictionary<Guid, HardmodeTotals> _hardmode = new();
    private readonly List<(Guid UserId, PlayerNumber Number)> _counted = new();
    private readonly List<Chart> _coOps = new();
    private readonly List<MondayFigure> _onMonday = new();
    private readonly LeaderboardHandler _handler;
    private DateTimeOffset _now = Start;

    public LeaderboardHandlerTests()
    {
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                _players.Where(p => ids.Contains(p.Id)).ToArray());
        _ratings.Setup(r => r.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _rows.Select(r =>
                (r, _hardmode.GetValueOrDefault(r.UserId) ?? new HardmodeTotals(0, 0, 0, 0, 0, 0))).ToArray());
        _charts.Setup(c => c.GetCoOpCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _coOps.ToArray());
        _scores.Setup(s => s.GetEveryonesLegacyTotals(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _legacy.ToArray());
        _numbers.Setup(n => n.GetNumbers(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<PlayerNumberKind> kinds, CancellationToken _) => _counted
                .Where(c => kinds.Contains(c.Number.Kind)).ToLookup(c => c.UserId, c => c.Number));
        _mondays.Setup(m => m.GetFigures(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _onMonday.ToLookup(f => f.UserId));
        _entries.Setup(e => e.GetFirstBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FirstBoards(null, null));
        _communities.Setup(c => c.GetUserCommunityMembers(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, IReadOnlyList<Guid>>());
        _rivals.Setup(r => r.GetRivalsOwnedBy(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalEdge>());

        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => _now);
        var cacheClock = new Mock<ISystemClock>();
        cacheClock.SetupGet(c => c.UtcNow).Returns(() => _now);
        _handler = new LeaderboardHandler(
            new MixStandingsReader(_ratings.Object, _scores.Object, _numbers.Object, _mondays.Object, _entries.Object,
                _charts.Object, _users.Object, new MemoryCache(new MemoryCacheOptions { Clock = cacheClock.Object }),
                clock.Object),
            new PlayerVisibilityReader(_communities.Object, _rivals.Object), _currentUser.Object);
    }

    private User Player(string name, double pumbility = 0, bool isPublic = true, string? country = null,
        Func<PlayerStatsRecordBuilder, PlayerStatsRecordBuilder>? ratings = null)
    {
        var user = new UserBuilder().WithName(name).WithIsPublic(isPublic);
        if (country != null) user = user.WithCountry(country);
        var player = user.Build();
        _players.Add(player);
        var row = new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(pumbility).WithPasses(0);
        _rows.Add((ratings == null ? row : ratings(row)).Build());
        return player;
    }

    private void Counted(User player, PlayerNumberKind kind, double value, int? count = null, Guid? chart = null)
    {
        _counted.Add((player.Id, new PlayerNumber(kind, value, count, chart)));
    }

    private void OnMonday(User player, double value, LeaderboardKind board = LeaderboardKind.Pumbility)
    {
        _onMonday.Add(new MondayFigure(player.Id, board, value));
    }

    private static (string, int, int?)[] Moves(LeaderboardPage page)
    {
        return page.Rows.Select(r => (r.Player.Name.ToString(), r.Place, r.PlaceOnMonday)).ToArray();
    }

    private void CountedFirsts(User player, int firsts, int played, int thatCount)
    {
        Counted(player, PlayerNumberKind.ChartFirsts, firsts);
        Counted(player, PlayerNumberKind.ChartsPlayed, played);
        Counted(player, PlayerNumberKind.ChartsThatCount, thatCount);
    }

    private User LegacyPlayer(string name, long netScore, int tripleS = 0)
    {
        var player = new UserBuilder().WithName(name).Build();
        _players.Add(player);
        _legacy.Add(new LegacyScoreTotals(player.Id, netScore, 3, 4, 3, tripleS, 2, 1, 0));
        return player;
    }

    private void SignIn(User? viewer)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(viewer != null);
        if (viewer != null) _currentUser.SetupGet(c => c.User).Returns(viewer);
    }

    private void GivenRivals(User viewer, params User[] rivals)
    {
        _rivals.Setup(r => r.GetRivalsOwnedBy(viewer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rivals.Select(r => new RivalEdge(Guid.NewGuid(), viewer.Id, r.Id, null, Start)).ToArray());
    }

    private void GivenCommunity(Name community, params User[] members)
    {
        foreach (var member in members)
            _communities.Setup(c => c.GetUserCommunityMembers(member.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Name, IReadOnlyList<Guid>>
                    { [community] = members.Select(m => m.Id).ToArray() });
    }

    private Task<LeaderboardPage> Board(LeaderboardKind? board = null, LeaderboardFilter? filter = null,
        string? find = null, int page = 1, MixEnum mix = MixEnum.Phoenix2)
    {
        return _handler.Handle(new GetLeaderboardQuery(mix, board, filter, find, page), CancellationToken.None);
    }

    private static (int, string)[] Places(LeaderboardPage page)
    {
        return page.Rows.Select(r => (r.Place, r.Player.Name.ToString())).ToArray();
    }

    [Theory]
    [InlineData("visitor", false)]
    [InlineData("stranger", false)]
    [InlineData("the player who rivals them", true)]
    [InlineData("the player they rival", false)]
    [InlineData("a member of their community", true)]
    [InlineData("themselves", true)]
    [Trait("Verifies", "BOARDS-002")]
    [Trait("Verifies", "BOARDS-003")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayerIsListedForWhoeverMaySeeThemAndPlacesRunOverTheRowsListed(string who, bool seen)
    {
        var hidden = Player("PlayerOne", 900, isPublic: false);
        var open = Player("PlayerFive", 800);
        var viewer = who switch
        {
            "visitor" => null,
            "themselves" => hidden,
            _ => Player("PlayerTwo")
        };
        if (who == "the player who rivals them") GivenRivals(viewer!, hidden);
        if (who == "the player they rival") GivenRivals(hidden, viewer!);
        if (who == "a member of their community") GivenCommunity(Crew, hidden, viewer!);
        SignIn(viewer);

        var page = await Board();

        Assert.Equal(seen ? new[] { (1, "PlayerOne"), (2, "PlayerFive") } : new[] { (1, "PlayerFive") }, Places(page));
        Assert.Equal(seen ? 2 : 1, page.Players);
        Assert.Equal(seen ? 2 : 1, page.Summary.Players);
        Assert.Equal(open.Id, page.Rows[^1].Player.Id);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    [Trait("Verifies", "BOARDS-007")]
    [Trait("Verifies", "BOARDS-008")]
    public async Task NothingOnTheBoardGivesAPrivatePlayerAwayToAStranger()
    {
        var hidden = Player("PlayerOne", 900, isPublic: false, country: "Chile");
        Player("PlayerFive", 800, country: "Chile");
        SignIn(Player("PlayerThree", 700, country: "Chile"));

        var pages = new[]
        {
            await Board(find: "PlayerOne"),
            await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Country)),
            await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Rivals)),
            await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Community, Crew))
        };

        Assert.All(pages, p =>
        {
            Assert.DoesNotContain(p.Rows, r => r.Player.Id == hidden.Id);
            Assert.Equal(2, p.Summary.Players);
        });
        Assert.Equal(2, pages[0].Players);
        Assert.Equal(new[] { (1, "PlayerFive"), (2, "PlayerThree") }, Places(pages[1]));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    public async Task EqualFiguresShareAPlaceTheNextOneSkipsAndTheTiedAreListedByName()
    {
        Player("PlayerEight", 700);
        Player("playerseven", 800);
        Player("PlayerFive", 900);
        Player("PlayerSeven A", 800);
        Player("PlayerNine", 700.004);

        Assert.Equal(new[]
        {
            (1, "PlayerFive"), (2, "playerseven"), (2, "PlayerSeven A"), (4, "PlayerNine"), (5, "PlayerEight")
        }, Places(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    public async Task ABoardListsOnlyFiguresAboveZeroAndTheHeaderCountsWhoIsOnAnyBoard()
    {
        Player("PlayerOne", 500, ratings: r => r.WithPumbility(500, singles: 500).WithTotalRating(500));
        Player("PlayerTwo", ratings: r => r.WithTotalRating(144));
        Player("PlayerThree");

        var pumbility = await Board();
        var doubles = await Board(LeaderboardKind.DoublesPumbility);

        Assert.Equal(new[] { (1, "PlayerOne") }, Places(pumbility));
        Assert.Empty(doubles.Rows);
        Assert.Equal(0, doubles.Players);
        Assert.Equal(1, doubles.Pages);
        Assert.Equal(2, pumbility.Summary.Players);
        Assert.Equal(Start, pumbility.Summary.ReadAt);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, new[] { LeaderboardKind.CoOp })]
    [InlineData(MixEnum.Phoenix2, new[]
    {
        LeaderboardKind.Hardmode, LeaderboardKind.SinglesHardmode, LeaderboardKind.DoublesHardmode, LeaderboardKind.CoOp
    })]
    [InlineData(MixEnum.Rise, new[] { LeaderboardKind.ChartFirsts })]
    [InlineData(MixEnum.RiseArcade, new[] { LeaderboardKind.ChartFirsts })]
    [Trait("Verifies", "BOARDS-004")]
    public async Task AMixWithPumbilityOffersPumbilityFirstThenCompletionThenItsOwn(MixEnum mix, LeaderboardKind[] own)
    {
        CountedFirsts(Player("PlayerOne"), firsts: 1, played: 9, thatCount: 1);

        var page = await Board(LeaderboardKind.NetScore, mix: mix);

        Assert.Equal(new[]
        {
            LeaderboardKind.Pumbility, LeaderboardKind.SinglesPumbility, LeaderboardKind.DoublesPumbility,
            LeaderboardKind.Completion
        }.Concat(own).Append(LeaderboardKind.WeeklyCharts).Append(LeaderboardKind.DailyStep), page.Boards);
        Assert.Equal(LeaderboardKind.Pumbility, page.Board);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-004")]
    public async Task ChartFirstsIsOfferedOnceAChartOnTheMixCounts()
    {
        var player = Player("PlayerOne", 500);
        CountedFirsts(player, firsts: 0, played: 9, thatCount: 0);

        var before = await Board(LeaderboardKind.ChartFirsts, mix: MixEnum.RiseArcade);

        Assert.DoesNotContain(LeaderboardKind.ChartFirsts, before.Boards);
        Assert.Equal(LeaderboardKind.Pumbility, before.Board);

        _counted.Clear();
        CountedFirsts(player, firsts: 1, played: 9, thatCount: 1);
        _now = Start.AddMinutes(1);
        var after = await Board(LeaderboardKind.ChartFirsts, mix: MixEnum.RiseArcade);

        Assert.Equal(LeaderboardKind.ChartFirsts, after.Board);
        Assert.Equal(new[] { (1, "PlayerOne") }, Places(after));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "BOARDS-004")]
    public async Task AnOlderMixOffersNetScoreAloneAndBreaksATieByPassesAtSss(MixEnum mix)
    {
        LegacyPlayer("PlayerOne", 5_000_000, tripleS: 1);
        LegacyPlayer("PlayerTwo", 5_000_000, tripleS: 4);
        LegacyPlayer("PlayerThree", 9_000_000);
        LegacyPlayer("PlayerFour", 5_000_000, tripleS: 1);
        LegacyPlayer("PlayerFive", 0, tripleS: 30);

        var page = await Board(LeaderboardKind.Completion, mix: mix);

        Assert.Equal(new[] { LeaderboardKind.NetScore }, page.Boards);
        Assert.Equal(LeaderboardKind.NetScore, page.Board);
        Assert.Equal(new[] { (1, "PlayerThree"), (2, "PlayerTwo"), (3, "PlayerFour"), (3, "PlayerOne") },
            Places(page));
        Assert.Equal(9_000_000, page.Rows[0].Figure);
        Assert.Equal(4, page.Rows[1].Figures.Legacy!.TripleS);
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, 17_828.40)]
    [InlineData(LeaderboardKind.SinglesPumbility, 17_001.25)]
    [InlineData(LeaderboardKind.DoublesPumbility, 16_500.75)]
    [InlineData(LeaderboardKind.Completion, 90_197)]
    [Trait("Verifies", "BOARDS-004")]
    public async Task EachBoardRanksByItsOwnFigureUnrounded(LeaderboardKind board, double figure)
    {
        Player("PlayerNine", ratings: r =>
            r.WithPumbility(17_828.40, 17_001.25, 16_500.75).WithTotalRating(91_240, coOps: 1_043.00));

        var row = Assert.Single((await Board(board)).Rows);

        Assert.Equal(figure, row.Figure);
    }

    [Theory]
    [InlineData(LeaderboardKind.Hardmode, 17_673.25, 50)]
    [InlineData(LeaderboardKind.SinglesHardmode, 9_001.5, 44)]
    [InlineData(LeaderboardKind.DoublesHardmode, 8_120.75, 12)]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task EachHardmodeBoardRanksByItsPoolsStoredTotalAndTiesShareAPlace(LeaderboardKind board,
        double figure, int held)
    {
        foreach (var name in new[] { "PlayerTen", "PlayerNine" })
            _hardmode[Player(name).Id] = new HardmodeTotals(17_673.25, 9_001.5, 8_120.75, 50, 44, 12);
        _hardmode[Player("PlayerEleven").Id] = new HardmodeTotals(100, 100, 100, 1, 1, 1);
        Player("PlayerTwelve", 9_000);

        var page = await Board(board);

        Assert.Equal(new[] { (1, "PlayerNine"), (1, "PlayerTen"), (3, "PlayerEleven") }, Places(page));
        var figures = page.Rows[0].Figures;
        Assert.Equal(figure, page.Rows[0].Figure);
        Assert.Equal(held, board switch
        {
            LeaderboardKind.SinglesHardmode => figures.SinglesHardmodeHeld,
            LeaderboardKind.DoublesHardmode => figures.DoublesHardmodeHeld,
            _ => figures.HardmodeHeld
        });
    }

    [Theory]
    [InlineData(LeaderboardKind.Hardmode)]
    [InlineData(LeaderboardKind.SinglesHardmode)]
    [InlineData(LeaderboardKind.DoublesHardmode)]
    [Trait("Verifies", "HARDMODE-006")]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task YourPlaceOnAHardmodeBoardCountsThePrivatePlayersYouMaySee(LeaderboardKind board)
    {
        User OnHardmode(string name, double total, bool isPublic = true)
        {
            var player = Player(name, isPublic: isPublic);
            _hardmode[player.Id] = new HardmodeTotals(total, total, total, 5, 5, 5);
            return player;
        }

        var rival = OnHardmode("PlayerOne", 900, isPublic: false);
        var clubmate = OnHardmode("PlayerTwo", 800, isPublic: false);
        OnHardmode("PlayerThree", 700, isPublic: false);
        OnHardmode("PlayerFour", 600);
        var you = OnHardmode("PlayerFive", 500, isPublic: false);
        OnHardmode("PlayerSix", 400);
        GivenRivals(you, rival);
        GivenCommunity(Crew, clubmate, you);
        SignIn(you);

        var page = await Board(board);

        Assert.Equal((4, 5), (page.Standing!.Place, page.Players));
        Assert.Equal((500, 5), (page.Yours!.Hardmode, page.Yours.HardmodeHeld));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 145, 1_763.20, 10.0)]
    [InlineData(MixEnum.Phoenix2, 1, 121.60, 100.0)]
    [InlineData(MixEnum.Phoenix, 145, 217_500, 50.0)]
    [Trait("Verifies", "BOARDS-014")]
    public async Task CoOpIsAShareOfAPerfectGameOnEveryCoOp(MixEnum mix, int coOps, double rating, double expected)
    {
        for (var i = 0; i < coOps; i++)
            _coOps.Add(new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2 + i % 4).WithMix(mix).Build());
        var player = Player("PlayerFifteen", ratings: r => r.WithTotalRating((int)rating, coOps: rating));
        Player("PlayerSixteen", 500);
        Counted(player, PlayerNumberKind.CoOpPasses, 15);

        var row = Assert.Single((await Board(LeaderboardKind.CoOp, mix: mix)).Rows);

        Assert.Equal(expected, row.Figure, 9);
        Assert.Equal((player.Id, 15), (row.Player.Id, row.Figures.CoOpsPassed));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    [Trait("Verifies", "BOARDS-015")]
    public async Task ChartFirstsRanksByHowManyAndSharesThemOverTheChartsThatCount()
    {
        CountedFirsts(Player("PlayerSixteen"), firsts: 214, played: 326, thatCount: 446);
        CountedFirsts(Player("PlayerSeventeen"), firsts: 214, played: 1_487, thatCount: 446);
        CountedFirsts(Player("PlayerEighteen"), firsts: 0, played: 3_001, thatCount: 446);

        var page = await Board(LeaderboardKind.ChartFirsts, mix: MixEnum.Rise);

        Assert.Equal(new[] { (1, "PlayerSeventeen"), (1, "PlayerSixteen") }, Places(page));
        Assert.Equal((214, 326, 100 * 214 / 446.0), (page.Rows[1].Figures.ChartFirsts,
            page.Rows[1].Figures.ChartsPlayed, page.Rows[1].Figures.ChartFirstsShare));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task APrivatePlayersFirstsShowToWhoeverMaySeeThem()
    {
        var hidden = Player("PlayerOne", isPublic: false);
        var viewer = Player("PlayerTwo");
        CountedFirsts(hidden, firsts: 300, played: 400, thatCount: 446);
        CountedFirsts(viewer, firsts: 12, played: 90, thatCount: 446);
        SignIn(viewer);
        Assert.Equal(new[] { (1, "PlayerTwo") }, Places(await Board(LeaderboardKind.ChartFirsts, mix: MixEnum.Rise)));

        GivenRivals(viewer, hidden);

        Assert.Equal(new[] { (1, "PlayerOne"), (2, "PlayerTwo") },
            Places(await Board(LeaderboardKind.ChartFirsts, mix: MixEnum.Rise)));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-001")]
    public async Task TheHeaderAlsoCountsWhoIsOnTheNewBoardsAlone()
    {
        _hardmode[Player("PlayerOne").Id] = new HardmodeTotals(320, 0, 320, 1, 0, 1);
        Player("PlayerTwo");

        Assert.Equal(1, (await Board()).Summary.Players);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public async Task CompletionCountsSinglesAndDoublesAloneAndSharesTheTotalOverThem()
    {
        var counted = Player("PlayerTen", 1, ratings: r => r.WithTotalRating(91_240, 1_043).WithPasses(412));
        Player("PlayerEleven", 1, ratings: r => r.WithTotalRating(50_000).WithPasses(200));
        Counted(counted, PlayerNumberKind.CoOpPasses, 12);

        var rows = (await Board(LeaderboardKind.Completion)).Rows;

        Assert.Equal(400, rows[0].Figures.SinglesAndDoublesPassed);
        Assert.Equal(90_197 / 400.0, rows[0].Figures.CompletionPerChart);
        Assert.Equal(412, rows[0].Figures.ChartsPassed);
        Assert.Null(rows[1].Figures.SinglesAndDoublesPassed);
        Assert.Null(rows[1].Figures.CompletionPerChart);
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "BOARDS-005")]
    public async Task OnAMixWithNoCoOpsEveryPassIsASingleOrADouble(MixEnum mix)
    {
        Player("PlayerTen", 1, ratings: r => r.WithTotalRating(6_000).WithPasses(20));

        var row = Assert.Single((await Board(LeaderboardKind.Completion, mix: mix)).Rows);

        Assert.Equal(20, row.Figures.SinglesAndDoublesPassed);
        Assert.Equal(300, row.Figures.CompletionPerChart);
    }

    [Theory]
    [InlineData(10, 1, RecapPlayerType.BalancedPlayer)]
    [InlineData(9, 1, null)]
    [InlineData(10, 0.99, null)]
    [Trait("Verifies", "RATING-014")]
    public async Task ThePlaystyleNeedsTenPassesAndAPointOfPumbility(int passes, double pumbility,
        RecapPlayerType? expected)
    {
        Player("PlayerSixteen", ratings: r =>
            r.WithPumbility(pumbility).WithPasses(passes).WithAverageScore(977_000));

        Assert.Equal(expected, Assert.Single((await Board()).Rows).Figures.Playstyle);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public async Task RivalsKeepsThePlayersYouHoldAndYouPlacedAgain()
    {
        for (var i = 0; i < 38; i++) Player($"Someone {i}", 1_000 + i);
        var rival = Player("PlayerTwelve", 900);
        var viewer = Player("PlayerEleven", 800);
        GivenRivals(viewer, rival);
        SignIn(viewer);

        var everyone = await Board();
        var rivals = await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Rivals));

        Assert.Equal(40, everyone.Standing!.Place);
        Assert.Equal(LeaderboardCrowd.Everyone, everyone.Filter.Crowd);
        Assert.Equal(new[] { (1, "PlayerTwelve"), (2, "PlayerEleven") }, Places(rivals));
        Assert.Equal(2, rivals.Standing!.Place);
        Assert.Equal(2, rivals.Players);
        Assert.Equal(LeaderboardCrowd.Rivals, rivals.Filter.Crowd);
        Assert.Equal(40, rivals.Summary.Players);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public async Task YourCountryAndEachOfYourCommunitiesKeepTheirOwnAndYou()
    {
        var viewer = Player("PlayerEleven", 500, country: "Chile");
        var countryman = Player("PlayerTwelve", 900, country: "chile");
        var clubmate = Player("PlayerThirteen", 700, country: "Peru");
        Player("PlayerFourteen", 600);
        GivenCommunity(Crew, viewer, clubmate);
        SignIn(viewer);

        var country = await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Country));
        var community = await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Community, Name.From("example crew")));

        Assert.Equal(new[] { countryman.Id, viewer.Id }, country.Rows.Select(r => r.Player.Id));
        Assert.Equal(new[] { clubmate.Id, viewer.Id }, community.Rows.Select(r => r.Player.Id));
        Assert.Equal(Name.From("Chile"), country.Country);
        Assert.Equal(new[] { Crew }, country.Communities);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public async Task ACommunityYouAreAloneInStillHasItsChip()
    {
        var viewer = Player("PlayerEleven", 500);
        Player("PlayerTwelve", 900);
        GivenCommunity(Crew, viewer);
        SignIn(viewer);

        var page = await Board(filter: new LeaderboardFilter(LeaderboardCrowd.Community, Crew));

        Assert.Equal(new[] { Crew }, page.Communities);
        Assert.Equal(new[] { (1, "PlayerEleven") }, Places(page));
    }

    [Theory]
    [InlineData(LeaderboardCrowd.Rivals)]
    [InlineData(LeaderboardCrowd.Country)]
    [InlineData(LeaderboardCrowd.Community)]
    [Trait("Verifies", "BOARDS-007")]
    public async Task AVisitorAskingForSomebodysCrowdGetsEveryone(LeaderboardCrowd crowd)
    {
        Player("PlayerEleven", 500, country: "Chile");
        Player("PlayerTwelve", 900);
        SignIn(null);

        var page = await Board(filter: new LeaderboardFilter(crowd, Crew));

        Assert.Equal(LeaderboardFilter.Everyone, page.Filter);
        Assert.Equal(2, page.Players);
        Assert.Null(page.Country);
        Assert.Empty(page.Communities);
        Assert.Null(page.Standing);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-008")]
    public async Task FindLooksThroughTheWholeBoardAndKeepsThePlace()
    {
        for (var i = 1; i <= 104; i++) Player(i == 71 ? "RivalTwelve" : $"Someone {i:000}", 10_000 - i);

        var found = await Board(find: " rivalt ", page: 3);
        var everybody = await Board(find: " ");

        Assert.Equal(new[] { (71, "RivalTwelve") }, Places(found));
        Assert.Equal((1, 1), (found.Page, found.Pages));
        Assert.Equal(104, found.Players);
        Assert.Equal(50, everybody.Rows.Count);
        Assert.Empty((await Board(find: "nobody at all")).Rows);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-008")]
    [Trait("Verifies", "BOARDS-009")]
    public async Task FiftyRowsAPageAndYourRowsPageWithIt()
    {
        User? viewer = null;
        for (var i = 1; i <= 93; i++)
        {
            var player = Player($"Someone {i:000}", 10_000 - i);
            if (i == 59) viewer = player;
        }

        SignIn(viewer);

        var first = await Board();
        var second = await Board(page: 2);

        Assert.Equal(new LeaderboardStanding(59, 2), first.Standing);
        Assert.Equal((50, 1, 50), (first.Rows.Count, first.Rows[0].Place, first.Rows[^1].Place));
        Assert.Equal((43, 51, 93), (second.Rows.Count, second.Rows[0].Place, second.Rows[^1].Place));
        Assert.Equal(2, second.Pages);
        Assert.Equal(2, (await Board(page: 99)).Page);
        Assert.Equal(1, (await Board(page: -4)).Page);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-009")]
    public async Task AViewerWithNoFigureHasNoPlace()
    {
        Player("PlayerOne", 900);
        SignIn(Player("PlayerTwo"));

        Assert.Null((await Board()).Standing);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-011")]
    public async Task AMixIsReadOnceAMinuteForEveryBoardAndEveryViewer()
    {
        var player = Player("PlayerFourteen", 17_801);
        SignIn(null);
        await Board();

        _rows[0] = new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(17_828).Build();
        _now = Start.AddSeconds(59);
        SignIn(player);
        Assert.Equal(17_801, (await Board()).Rows[0].Figure);
        await Board(LeaderboardKind.Completion);
        _ratings.Verify(r => r.GetEveryonesStats(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        _numbers.Verify(n => n.GetNumbers(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), Times.Once);

        _now = Start.AddSeconds(60);
        var page = await Board();

        Assert.Equal(17_828, page.Rows[0].Figure);
        Assert.Equal(_now, page.Summary.ReadAt);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task ARowSaysWhereItsPlayerWasOnMonday()
    {
        for (var i = 1; i <= 30; i++) OnMonday(Player($"Someone {i:00}", i <= 26 ? 10_000 - i : 9_000 - i), 10_000 - i);
        OnMonday(Player("PlayerTwentyThree", 9_500), 9_000);

        var row = (await Board()).Rows.Single(r => r.Player.Name == Name.From("PlayerTwentyThree"));

        Assert.Equal((27, 31), (row.Place, row.PlaceOnMonday));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task SomebodyGoingPrivateMovesNobodyAndShowsNoArrowToWhoeverStillSeesThem()
    {
        var hidden = Player("PlayerOne", 900, isPublic: false);
        var viewer = Player("PlayerTwo", 800);
        var third = Player("PlayerThree", 700);
        OnMonday(hidden, 900);
        OnMonday(viewer, 800);
        OnMonday(third, 700);
        SignIn(null);

        Assert.Equal(new[] { ("PlayerTwo", 1, (int?)1), ("PlayerThree", 2, 2) }, Moves(await Board()));

        GivenRivals(viewer, hidden);
        SignIn(viewer);
        Assert.Equal(new[] { ("PlayerOne", 1, (int?)1), ("PlayerTwo", 2, 2), ("PlayerThree", 3, 3) }, Moves(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task WhoeverHadNoFigureOnMondayHasNoPlaceThenAndPushesNobodyDownInMondaysPlaces()
    {
        Player("PlayerNew", 950);
        OnMonday(Player("PlayerOne", 900), 850);
        OnMonday(Player("PlayerTwo", 880), 880);
        OnMonday(Player("PlayerThree", 850), 850);
        OnMonday(Player("PlayerGone"), 990);

        Assert.Equal(new[] { ("PlayerNew", 1, (int?)null), ("PlayerOne", 2, 2), ("PlayerTwo", 3, 1), ("PlayerThree", 4, 2) },
            Moves(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task SumsThatDifferOnlyInTheLastBitShareAPlaceNowAndOnMonday()
    {
        const double oneWay = 387.18 + 372.32 + 356.64;
        const double theOther = 387.18 + (372.32 + 356.64);
        Assert.NotEqual(oneWay, theOther);
        OnMonday(Player("PlayerSix", oneWay), theOther);
        OnMonday(Player("PlayerSeven", theOther), oneWay);
        OnMonday(Player("PlayerEight", oneWay - .000_1), oneWay - .000_1);

        Assert.Equal(new[] { ("PlayerSeven", 1, (int?)1), ("PlayerSix", 1, 1), ("PlayerEight", 3, 3) }, Moves(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task EachBoardComparesWithItsOwnMonday()
    {
        var player = Player("PlayerOne", ratings: r => r.WithPumbility(900, singles: 500));
        var other = Player("PlayerTwo", ratings: r => r.WithPumbility(800, singles: 600));
        OnMonday(player, 900);
        OnMonday(other, 800);
        OnMonday(player, 500, LeaderboardKind.SinglesPumbility);
        OnMonday(other, 400, LeaderboardKind.SinglesPumbility);

        Assert.Equal(new[] { ("PlayerOne", 1, (int?)1), ("PlayerTwo", 2, 2) }, Moves(await Board()));
        Assert.Equal(new[] { ("PlayerTwo", 1, (int?)2), ("PlayerOne", 2, 1) },
            Moves(await Board(LeaderboardKind.SinglesPumbility)));
    }

    [Theory]
    [InlineData(LeaderboardCrowd.Rivals)]
    [InlineData(LeaderboardCrowd.Country)]
    [InlineData(LeaderboardCrowd.Community)]
    [Trait("Verifies", "BOARDS-019")]
    public async Task OnlyEveryoneComparesWithMonday(LeaderboardCrowd crowd)
    {
        var viewer = Player("PlayerOne", 900, country: "Chile");
        var other = Player("PlayerTwo", 800, country: "Chile");
        OnMonday(viewer, 700);
        OnMonday(other, 750);
        GivenRivals(viewer, other);
        GivenCommunity(Crew, viewer, other);
        SignIn(viewer);

        var page = await Board(filter: new LeaderboardFilter(crowd, crowd == LeaderboardCrowd.Community ? Crew : (Name?)null));

        Assert.Equal(crowd, page.Filter.Crowd);
        Assert.Equal(new[] { ("PlayerOne", 1, (int?)null), ("PlayerTwo", 2, null) }, Moves(page));
        Assert.Equal(new[] { ("PlayerOne", 1, (int?)2), ("PlayerTwo", 2, 1) }, Moves(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    [Trait("Verifies", "BOARDS-008")]
    public async Task ASearchKeepsWhereTheFoundPlayerWas()
    {
        OnMonday(Player("PlayerOne", 900), 700);
        OnMonday(Player("RivalTwelve", 800), 750);

        Assert.Equal(new[] { ("RivalTwelve", 2, (int?)1) }, Moves(await Board(find: "rivalt")));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    public async Task NetScoreHasNoMonday()
    {
        LegacyPlayer("PlayerOne", 5_000_000);

        var page = await Board(mix: MixEnum.XX);

        Assert.Equal(new[] { ("PlayerOne", 1, (int?)null) }, Moves(page));
        _mondays.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    [Trait("Verifies", "BOARDS-016")]
    [Trait("Verifies", "BOARDS-017")]
    public async Task APlayerWithEntriesAndNoRatingsIsOnTheTwoBoardsAndInTheHeadersCount()
    {
        Player("PlayerOne", 500);
        var typedOnly = new UserBuilder().WithName("PlayerTwo").Build();
        _players.Add(typedOnly);
        Counted(typedOnly, PlayerNumberKind.WeeklyCharts, 1_334.70, 3);
        Counted(typedOnly, PlayerNumberKind.BestWeek, 700.25);
        Counted(typedOnly, PlayerNumberKind.DailyStep, 690, 2);

        var weekly = await Board(LeaderboardKind.WeeklyCharts);
        var daily = await Board(LeaderboardKind.DailyStep);

        var row = Assert.Single(weekly.Rows);
        Assert.Equal((typedOnly.Id, 1_334.70, 3, 700.25),
            (row.Player.Id, row.Figure, row.Figures.WeeksCounted, row.Figures.BestWeek));
        row = Assert.Single(daily.Rows);
        Assert.Equal((690, 2, 345), (row.Figure, row.Figures.DaysCounted, row.Figures.DailyStepAverage));
        Assert.Equal(2, weekly.Summary.Players);
        Assert.Equal(new[] { (1, "PlayerOne") }, Places(await Board()));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public async Task ABoardSaysHowManyWeeksAndDaysTheMixHasHad()
    {
        _entries.Setup(e => e.GetFirstBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FirstBoards(new DateOnly(2026, 7, 13), new DateOnly(2026, 7, 24)));
        Player("PlayerOne", 500);

        Assert.Equal(new BoardsSoFar(24, 130), (await Board(LeaderboardKind.WeeklyCharts)).SoFar);
        Assert.Equal(new BoardsSoFar(1, 1), (await Board(LeaderboardKind.WeeklyCharts, mix: MixEnum.RiseArcade)).SoFar);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    public async Task WhoMaySeeAPrivatePlayerIsAskedAgainOnEveryLook()
    {
        var hidden = Player("PlayerOne", 900, isPublic: false);
        var viewer = Player("PlayerTwo", 800);
        SignIn(viewer);
        Assert.Equal(1, (await Board()).Players);

        GivenRivals(viewer, hidden);

        Assert.Equal(new[] { (1, "PlayerOne"), (2, "PlayerTwo") }, Places(await Board()));
    }

    private Task<NumberCards> Cards(MixEnum mix = MixEnum.Phoenix2)
    {
        return _handler.Handle(new GetNumberCardsQuery(mix), CancellationToken.None);
    }

    private void CountedAlot(User player)
    {
        foreach (var kind in Enum.GetValues<PlayerNumberKind>()) Counted(player, kind, 1_000, 10);
    }

    public static TheoryData<MixEnum, LeaderboardKind[]> NumbersOfEachMix()
    {
        LeaderboardKind[] How(LeaderboardKind passes, params LeaderboardKind[] rough) => new[]
        {
            LeaderboardKind.ArrowsPressed, LeaderboardKind.TimePlayed, LeaderboardKind.Plays, LeaderboardKind.DaysPlayed,
            LeaderboardKind.Perfects, LeaderboardKind.LongestStreak, LeaderboardKind.PerfectGames, passes, LeaderboardKind.Bads
        }.Concat(rough).Append(LeaderboardKind.MostTries).ToArray();

        return new TheoryData<MixEnum, LeaderboardKind[]>
        {
            { MixEnum.Phoenix, How(LeaderboardKind.ChartsPassed, LeaderboardKind.RoughGames, LeaderboardKind.StageBreaks) },
            { MixEnum.Phoenix2, How(LeaderboardKind.ChartsPassed, LeaderboardKind.RoughGames, LeaderboardKind.StageBreaks) },
            { MixEnum.Rise, How(LeaderboardKind.FullCombos, LeaderboardKind.Misses) },
            { MixEnum.RiseArcade, How(LeaderboardKind.ChartsPassed, LeaderboardKind.Misses) }
        };
    }

    [Theory]
    [MemberData(nameof(NumbersOfEachMix))]
    [Trait("Verifies", "NUMBERS-007")]
    [Trait("Verifies", "NUMBERS-010")]
    public async Task EachMixHasACardAndABoardForItsOwnNumbersInOrder(MixEnum mix, LeaderboardKind[] expected)
    {
        CountedAlot(Player("PlayerOne", ratings: r => r.WithPasses(7)));

        Assert.Equal(expected, (await Cards(mix)).Cards.Select(c => c.Number));
        Assert.Equal(expected, (await Board(mix: mix)).Numbers);
        foreach (var number in Enum.GetValues<LeaderboardKind>().Where(k => k >= LeaderboardKind.ArrowsPressed))
            Assert.Equal(expected.Contains(number) ? number : LeaderboardKind.Pumbility, (await Board(number, mix: mix)).Board);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-007")]
    public async Task AnOlderMixHasNoNumbers()
    {
        LegacyPlayer("PlayerOne", 5_000_000);

        var page = await Board(LeaderboardKind.Plays, mix: MixEnum.XX);

        Assert.Empty(page.Numbers);
        Assert.Equal(LeaderboardKind.NetScore, page.Board);
    }

    [Theory]
    [InlineData("visitor", false)]
    [InlineData("stranger", false)]
    [InlineData("the player who rivals them", false)]
    [InlineData("the player they rival", false)]
    [InlineData("a member of their community", false)]
    [InlineData("themselves", true)]
    [Trait("Verifies", "NUMBERS-010")]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersNumbersAreTheirsAlone(string who, bool seen)
    {
        var hidden = Player("PlayerSixteen", isPublic: false, country: "Chile", ratings: r => r.WithPasses(900));
        CountedAlot(hidden);
        for (var i = 1; i <= 4; i++)
        {
            var open = Player($"PlayerOpen{i}", country: "Chile", ratings: r => r.WithPasses(901 + i));
            foreach (var kind in Enum.GetValues<PlayerNumberKind>()) Counted(open, kind, 1_000 + i, 10);
        }

        var viewer = who switch
        {
            "visitor" => null,
            "themselves" => hidden,
            _ => Player("PlayerSeventeen", country: "Chile")
        };
        if (who == "the player who rivals them") GivenRivals(viewer!, hidden);
        if (who == "the player they rival") GivenRivals(hidden, viewer!);
        if (who == "a member of their community") GivenCommunity(Crew, hidden, viewer!);
        SignIn(viewer);

        foreach (var mix in new[] { MixEnum.Phoenix2, MixEnum.Rise })
        foreach (var card in (await Cards(mix)).Cards)
        {
            Assert.DoesNotContain(card.First, r => r.Player.Id == hidden.Id);
            Assert.Equal(seen ? (hidden.Id, 5, 1) : ((Guid, int, int)?)null,
                card.You is { } you ? (you.Player.Id, you.Place, card.LeftOut) : null);

            var boards = new[]
            {
                await Board(card.Number, mix: mix),
                await Board(card.Number, find: "PlayerSixteen", mix: mix),
                await Board(card.Number, new LeaderboardFilter(LeaderboardCrowd.Rivals), mix: mix),
                await Board(card.Number, new LeaderboardFilter(LeaderboardCrowd.Country), mix: mix),
                await Board(card.Number, new LeaderboardFilter(LeaderboardCrowd.Community, Crew), mix: mix)
            };
            Assert.All(boards, b => Assert.Equal(card.Number, b.Board));
            Assert.All(boards, b => Assert.Equal(seen, b.Rows.Any(r => r.Player.Id == hidden.Id)));
            Assert.Equal(seen ? 5 : 4, boards[0].Players);
            Assert.Equal(seen ? new LeaderboardStanding(5, 1) : null, boards[0].Standing);
            Assert.Equal(viewer?.Id == hidden.Id ? 1_000 : 0, boards[0].Yours?.Numbers?.Plays ?? 0);
        }
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task ThePlayersInTheHeaderDontGiveAwayAPrivateRivalWhoHasNothingButNumbers(bool isPublic, int players)
    {
        var rival = Player("PlayerSixteen", isPublic: isPublic);
        CountedAlot(rival);
        _counted.RemoveAll(c => c.Number.Kind is PlayerNumberKind.WeeklyCharts or PlayerNumberKind.DailyStep);
        var viewer = Player("PlayerSeventeen", 900);
        GivenRivals(viewer, rival);
        SignIn(viewer);

        Assert.Equal(players, (await Board()).Summary.Players);
        Assert.Equal(players, (await Board(LeaderboardKind.Plays)).Summary.Players);
        Assert.Equal(players, (await Cards()).Summary.Players);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task AnotherBoardsRowOfAPrivateRivalCarriesNoNumbers()
    {
        var hidden = Player("PlayerSixteen", 900, isPublic: false);
        var viewer = Player("PlayerSeventeen", 800);
        CountedAlot(hidden);
        CountedAlot(viewer);
        GivenRivals(viewer, hidden);
        SignIn(viewer);

        var rows = (await Board()).Rows;

        Assert.Equal(new[] { hidden.Id, viewer.Id }, rows.Select(r => r.Player.Id));
        Assert.Null(rows[0].Figures.Numbers);
        Assert.Equal(1_000, rows[1].Figures.Numbers!.Plays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task EachNumberRanksByItsOwnFigureAndBringsTheSecondOne()
    {
        var chart = Guid.NewGuid();
        var player = Player("PlayerNineteen", ratings: r => r.WithPasses(412).WithCompetitiveLevels(21.63, 21, 22));
        var values = new Dictionary<PlayerNumberKind, double>
        {
            [PlayerNumberKind.ArrowsPressed] = 1_131_468, [PlayerNumberKind.Perfects] = 1_020_584, [PlayerNumberKind.Bads] = 6_204,
            [PlayerNumberKind.Misses] = 22_480, [PlayerNumberKind.TimePlayed] = 177_120.75, [PlayerNumberKind.Plays] = 1_590,
            [PlayerNumberKind.JudgedPlays] = 1_284, [PlayerNumberKind.DaysPlayed] = 71, [PlayerNumberKind.StageBreaks] = 211,
            [PlayerNumberKind.RoughGames] = 88, [PlayerNumberKind.LongestStreak] = 9, [PlayerNumberKind.StreakLowestLevel] = 17,
            [PlayerNumberKind.StreakHighestLevel] = 22, [PlayerNumberKind.PerfectGames] = 5, [PlayerNumberKind.FullCombos] = 6,
            [PlayerNumberKind.Steps] = 604_203.9, [PlayerNumberKind.FullImports] = 6
        };
        foreach (var (kind, value) in values) Counted(player, kind, value, 1_300);
        Counted(player, PlayerNumberKind.MostTries, 41, 41, chart);

        async Task<double> Figure(LeaderboardKind number, MixEnum mix = MixEnum.Phoenix2) =>
            Assert.Single((await Board(number, mix: mix)).Rows).Figure;

        Assert.Equal(1_131_468, await Figure(LeaderboardKind.ArrowsPressed));
        Assert.Equal(177_120.75, await Figure(LeaderboardKind.TimePlayed));
        Assert.Equal(1_590, await Figure(LeaderboardKind.Plays));
        Assert.Equal(71, await Figure(LeaderboardKind.DaysPlayed));
        Assert.Equal(1_020_584, await Figure(LeaderboardKind.Perfects));
        Assert.Equal(9, await Figure(LeaderboardKind.LongestStreak));
        Assert.Equal(5, await Figure(LeaderboardKind.PerfectGames));
        Assert.Equal(412, await Figure(LeaderboardKind.ChartsPassed));
        Assert.Equal(6, await Figure(LeaderboardKind.FullCombos, MixEnum.Rise));
        Assert.Equal(6_204, await Figure(LeaderboardKind.Bads));
        Assert.Equal(22_480, await Figure(LeaderboardKind.Misses, MixEnum.Rise));
        Assert.Equal(88, await Figure(LeaderboardKind.RoughGames));
        Assert.Equal(211, await Figure(LeaderboardKind.StageBreaks));
        Assert.Equal(41, await Figure(LeaderboardKind.MostTries));

        var numbers = (await Board(LeaderboardKind.MostTries)).Rows[0].Figures.Numbers!;
        Assert.Equal(chart, numbers.MostTriesChartId);
        Assert.Equal(100 * 1_020_584 / 1_131_468.0, numbers.PerfectsShare);
        Assert.Equal(177_120.75 / 71, numbers.TimePerDay.TotalSeconds, 6);
        Assert.Equal(1_590 / 71.0, numbers.PlaysPerDay);
        Assert.Equal(6_204 / 1_300.0, numbers.BadsPerPlay);
        Assert.Equal(22_480 / 1_300.0, (await Board(LeaderboardKind.Misses, mix: MixEnum.Rise)).Rows[0].Figures.Numbers!.MissesPerPlay);
        Assert.Equal((100 * 88 / 1_590.0, 100 * 211 / 1_590.0), (numbers.RoughGamesShare, numbers.StageBreaksShare));
        Assert.Equal((17, 22), (numbers.StreakLowestLevel, numbers.StreakHighestLevel));
        Assert.Equal((1_284, 306, 6), (numbers.PlaysWithJudgments, numbers.PlaysWithoutJudgments, numbers.FullImports));
        Assert.Equal(1_131_468 / 1_300.0 * 306, numbers.ArrowsWithoutJudgments, 6);
        Assert.Equal(604_203.9, numbers.Steps);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task APlayerAtZeroIsOnNoNumbersBoard()
    {
        var player = Player("PlayerOne", 500);
        foreach (var kind in Enum.GetValues<PlayerNumberKind>()) Counted(player, kind, 0, 0);

        Assert.All((await Cards()).Cards, c => Assert.Empty(c.First));
        var numbers = (await Board()).Rows[0].Figures.Numbers!;
        Assert.Equal((0, 0, 0, 0), (numbers.PerfectsShare, numbers.BadsPerPlay, numbers.PlaysPerDay, numbers.ArrowsWithoutJudgments));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    public async Task ACardShowsTheFirstThreeThenHowManyAreLeftOutThenYou()
    {
        User? viewer = null;
        for (var i = 1; i <= 88; i++)
        {
            var player = Player($"Someone {i:00}");
            Counted(player, PlayerNumberKind.ArrowsPressed, 100_000 - i);
            if (i == 25) viewer = player;
        }

        SignIn(viewer);

        var card = (await Cards()).Cards.Single(c => c.Number == LeaderboardKind.ArrowsPressed);

        Assert.Equal(new[] { (1, "Someone 01"), (2, "Someone 02"), (3, "Someone 03") },
            card.First.Select(r => (r.Place, r.Player.Name.ToString())));
        Assert.Equal((21, 25, viewer!.Id), (card.LeftOut, card.You!.Place, card.You.Player.Id));
        Assert.Null((await Cards()).Cards.Single(c => c.Number == LeaderboardKind.Plays).You);

        SignIn(null);
        Assert.Null((await Cards()).Cards.Single(c => c.Number == LeaderboardKind.ArrowsPressed).You);
    }

    [Theory]
    [InlineData("PlayerA", null, 0)]
    [InlineData("PlayerC", null, 0)]
    [InlineData("PlayerD", 3, 0)]
    [InlineData("PlayerE", 5, 1)]
    [Trait("Verifies", "NUMBERS-010")]
    public async Task WhoeverIsOnTheCardAlreadyHasNoSecondRowAndATieKeepsItsPlace(string viewer, int? place, int leftOut)
    {
        foreach (var (name, days) in new[] { ("PlayerA", 90), ("PlayerB", 80), ("PlayerC", 70), ("PlayerD", 70), ("PlayerE", 60) })
            Counted(Player(name), PlayerNumberKind.DaysPlayed, days);
        SignIn(_players.Single(p => p.Name == Name.From(viewer)));

        var card = (await Cards()).Cards.Single(c => c.Number == LeaderboardKind.DaysPlayed);

        Assert.Equal(new[] { "PlayerA", "PlayerB", "PlayerC" }, card.First.Select(r => r.Player.Name.ToString()));
        Assert.Equal((place, leftOut), (card.You?.Place, card.LeftOut));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "BOARDS-019")]
    public async Task ANumbersBoardHasNoMonday()
    {
        var player = Player("PlayerOne", 900);
        CountedAlot(player);
        OnMonday(player, 800);

        var page = await Board();

        Assert.Equal(1, page.Rows[0].PlaceOnMonday);
        foreach (var number in page.Numbers.Where(n => n != LeaderboardKind.ChartsPassed))
            Assert.Null(Assert.Single((await Board(number)).Rows).PlaceOnMonday);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-011")]
    public async Task EveryNumberComesWithTheOneReadOfTheMix()
    {
        CountedAlot(Player("PlayerOne", 900));

        await Board();
        await Cards();
        await Board(LeaderboardKind.Plays);

        _numbers.Verify(n => n.GetNumbers(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        _ratings.Verify(r => r.GetEveryonesStats(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }

    private Task<LeaderboardsOverview> Overview(MixEnum mix = MixEnum.Phoenix2)
    {
        return _handler.Handle(new GetLeaderboardsOverviewQuery(mix), CancellationToken.None);
    }

    private User OnEveryBoard(string name, double figure, bool isPublic = true)
    {
        var player = Player(name, isPublic: isPublic,
            ratings: r => r.WithPumbility(figure, figure + 1, figure + 2).WithTotalRating((int)figure + 500, coOps: 100));
        _hardmode[player.Id] = new HardmodeTotals(figure, figure, figure, 1, 1, 1);
        foreach (var kind in new[] { PlayerNumberKind.WeeklyCharts, PlayerNumberKind.DailyStep, PlayerNumberKind.ChartFirsts })
            Counted(player, kind, figure);
        return player;
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, new[] { LeaderboardKind.Hardmode, LeaderboardKind.CoOp })]
    [InlineData(MixEnum.Phoenix, new[] { LeaderboardKind.CoOp })]
    [InlineData(MixEnum.Rise, new[] { LeaderboardKind.ChartFirsts })]
    [InlineData(MixEnum.RiseArcade, new[] { LeaderboardKind.ChartFirsts })]
    [Trait("Verifies", "BOARDS-020")]
    public async Task TheOverviewHasEachBoardOfTheMixInOrderWithoutItsPools(MixEnum mix, LeaderboardKind[] own)
    {
        _coOps.Add(new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build());
        OnEveryBoard("PlayerOne", 900);

        var overview = await Overview(mix);

        Assert.Equal(new[] { LeaderboardKind.Pumbility, LeaderboardKind.Completion }.Concat(own)
            .Append(LeaderboardKind.WeeklyCharts).Append(LeaderboardKind.DailyStep), overview.Boards.Select(b => b.Board));
        Assert.Equal((Start, 1), (overview.Summary.ReadAt, overview.Summary.Players));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-020")]
    public async Task EachBoardSaysWhoLeadsItAndWhereYouAreOrThatYouAreNotOnIt()
    {
        _coOps.Add(new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build());
        for (var i = 1; i <= 39; i++) OnMonday(Player($"Someone {i:00}", 20_000 - i), 20_000 - i);
        var viewer = Player("PlayerTwentyFour", 17_828.40);
        OnMonday(viewer, 19_998.5);
        var coOps = Player("PlayerCoOps", ratings: r => r.WithTotalRating(110, coOps: 110));
        SignIn(viewer);

        var boards = (await Overview()).Boards;

        var pumbility = boards.Single(b => b.Board == LeaderboardKind.Pumbility);
        Assert.Equal((40, "Someone 01", 1, 19_999), (pumbility.Players, pumbility.Leader.Player.Name.ToString(),
            pumbility.Leader.Place, pumbility.Leader.Figure));
        Assert.Equal((viewer.Id, 40, 2, 17_828.40), (pumbility.You!.Player.Id, pumbility.You.Place,
            pumbility.You.PlaceOnMonday, pumbility.You.Figure));
        var coOp = boards.Single(b => b.Board == LeaderboardKind.CoOp);
        Assert.Equal((1, coOps.Id), (coOp.Players, coOp.Leader.Player.Id));
        Assert.Null(coOp.You);

        SignIn(null);
        Assert.All((await Overview()).Boards, b => Assert.Null(b.You));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "BOARDS-020")]
    public async Task ABoardNobodyIsOnIsLeftOut(MixEnum mix)
    {
        var player = Player("PlayerOne", 500, ratings: r => r.WithPumbility(500).WithTotalRating(500));
        CountedFirsts(player, firsts: 0, played: 9, thatCount: 0);
        Counted(player, PlayerNumberKind.WeeklyCharts, 0, 0);
        Counted(Player("PlayerOnlyRivalsSee", isPublic: false), PlayerNumberKind.DailyStep, 340, 1);

        Assert.Equal(new[] { LeaderboardKind.Pumbility, LeaderboardKind.Completion }, (await Overview(mix)).Boards.Select(b => b.Board));
    }

    [Theory]
    [InlineData("visitor", false)]
    [InlineData("stranger", false)]
    [InlineData("the player who rivals them", true)]
    [InlineData("a member of their community", true)]
    [InlineData("themselves", true)]
    [Trait("Verifies", "BOARDS-020")]
    [Trait("Verifies", "BOARDS-021")]
    [Trait("Verifies", "BOARDS-022")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayerLeadsAndClimbsForWhoeverMaySeeThemAndTheirNumbersAddToNobodysSums(string who, bool seen)
    {
        var hidden = OnEveryBoard("PlayerTwentySeven", 900, isPublic: false);
        var open = OnEveryBoard("PlayerFive", 800);
        OnMonday(hidden, 700);
        OnMonday(open, 750);
        foreach (var (player, hours) in new[] { (hidden, 40), (open, 1_200), (OnEveryBoard("PlayerSix", 600), 700) })
        {
            Counted(player, PlayerNumberKind.ArrowsPressed, 1_000 * hours, 10);
            Counted(player, PlayerNumberKind.TimePlayed, 3_600 * hours);
            Counted(player, PlayerNumberKind.Plays, 10 * hours);
            Counted(player, PlayerNumberKind.PerfectGames, hours);
        }

        var viewer = who switch { "visitor" => null, "themselves" => hidden, _ => Player("PlayerTwo") };
        if (who == "the player who rivals them") GivenRivals(viewer!, hidden);
        if (who == "a member of their community") GivenCommunity(Crew, hidden, viewer!);
        SignIn(viewer);

        var overview = await Overview();

        Assert.All(overview.Boards, b => Assert.Equal((seen ? hidden.Id : open.Id, seen ? 3 : 2), (b.Leader.Player.Id, b.Players)));
        Assert.Equal(seen ? new[] { (hidden.Id, 1, 1) } : Array.Empty<(Guid, int, int)>(),
            overview.Climbing.Select(c => (c.Row.Player.Id, c.Row.Place, c.PlacesGained)));
        Assert.Equal(new EveryoneTogether(1_900_000, TimeSpan.FromHours(1_900), 19_000, 1_900), overview.Together);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public async Task TheClimbersComeFromTheBoardsOnTheOverviewAndNotFromTheirPools()
    {
        OnMonday(Player("PlayerOne", ratings: r => r.WithPumbility(900, singles: 500)), 500, LeaderboardKind.SinglesPumbility);
        OnMonday(Player("PlayerTwo", ratings: r => r.WithPumbility(800, singles: 600)), 400, LeaderboardKind.SinglesPumbility);

        Assert.Equal(2, (await Board(LeaderboardKind.SinglesPumbility)).Rows[0].PlaceOnMonday);
        Assert.Empty((await Overview()).Climbing);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public async Task NobodyHasClimbedOnAMondayMorningOrBeforeTheFirstMonday()
    {
        var players = Enumerable.Range(1, 12).Select(i => OnEveryBoard($"Player {i:00}", 900 - i)).ToArray();
        Assert.Empty((await Overview()).Climbing);

        foreach (var player in players)
        foreach (var board in new[] { LeaderboardKind.Pumbility, LeaderboardKind.Hardmode, LeaderboardKind.WeeklyCharts, LeaderboardKind.DailyStep })
            OnMonday(player, _hardmode[player.Id].All, board);
        _now = Start.AddMinutes(1);

        Assert.Empty((await Overview()).Climbing);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "BOARDS-011")]
    [Trait("Verifies", "BOARDS-020")]
    public async Task TheOverviewAsksForExactlyWhatOneBoardDoes(MixEnum mix)
    {
        SignIn(OnEveryBoard("PlayerOne", 900));
        var ports = new Mock[] { _charts, _communities, _numbers, _mondays, _entries, _ratings, _rivals, _scores, _users };

        string[] Asked()
        {
            var asked = ports.SelectMany(p => p.Invocations.Select(i => i.Method.Name)).ToArray();
            foreach (var port in ports) port.Invocations.Clear();
            return asked;
        }

        await Board(mix: mix);
        var byOneBoard = Asked();
        await Overview(mix);
        var byTheOverviewAfterIt = Asked();
        _now = Start.AddMinutes(1);
        await Overview(mix);
        var byTheOverview = Asked();
        await Board(mix: mix);

        Assert.Equal(byOneBoard, byTheOverview);
        Assert.Equal(byTheOverviewAfterIt, Asked());
        Assert.True(byTheOverviewAfterIt.Length < byTheOverview.Length);
    }

    private Task<PlayerStandings> Standings(User player, MixEnum mix = MixEnum.Phoenix2)
    {
        return _handler.Handle(new GetPlayerStandingsQuery(mix, player.Id), CancellationToken.None);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, new[] { LeaderboardKind.Hardmode, LeaderboardKind.CoOp })]
    [InlineData(MixEnum.Phoenix, new[] { LeaderboardKind.CoOp })]
    [InlineData(MixEnum.Rise, new[] { LeaderboardKind.ChartFirsts })]
    [InlineData(MixEnum.RiseArcade, new[] { LeaderboardKind.ChartFirsts })]
    [Trait("Verifies", "PLAYER-015")]
    public async Task APlayersPageHasTheOverviewsBoardsThatTheyAreOn(MixEnum mix, LeaderboardKind[] own)
    {
        _coOps.Add(new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build());
        var player = OnEveryBoard("PlayerOne", 900);
        var onOneBoard = Player("PlayerTwo", 700);
        OnEveryBoard("PlayerThree", 800);

        var expected = new[] { LeaderboardKind.Pumbility, LeaderboardKind.Completion }.Concat(own)
            .Concat(new[] { LeaderboardKind.WeeklyCharts, LeaderboardKind.DailyStep });
        Assert.Equal(expected, (await Standings(player, mix)).Boards.Select(b => b.Board));
        Assert.Equal(new[] { new PlayerPlace(LeaderboardKind.Pumbility, 3, 3, 700) },
            (await Standings(onOneBoard, mix)).Boards);
        Assert.Empty((await Standings(Player("PlayerFour"), mix)).Boards);
    }

    [Fact]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    public async Task APlaceOnAPlayersPageIsTheOneTheViewersOwnBoardGives()
    {
        var hidden = OnEveryBoard("PlayerSix", 900, isPublic: false);
        var player = OnEveryBoard("PlayerSeven", 800);
        var rival = OnEveryBoard("PlayerEight", 700);
        foreach (var (counted, plays) in new[] { (hidden, 90), (player, 80), (rival, 70) })
            Counted(counted, PlayerNumberKind.Plays, plays);
        GivenRivals(rival, hidden);

        foreach (var (viewer, place) in new[] { ((User?)null, 1), (rival, 2), (hidden, 2) })
        {
            SignIn(viewer);
            var standings = await Standings(player);
            var ofThoseSeen = (await Board()).Players;

            Assert.All(standings.Boards, b => Assert.Equal((place, ofThoseSeen), (b.Place, b.Players)));
            Assert.Equal((await Board(LeaderboardKind.Plays)).Rows.Single(r => r.Player.Id == player.Id).Place,
                standings.InNumbers!.Numbers.Single(n => n.Board == LeaderboardKind.Plays).Place);
        }
    }

    [Theory]
    [InlineData("visitor", false, false)]
    [InlineData("stranger", false, false)]
    [InlineData("the player who rivals them", true, false)]
    [InlineData("a member of their community", true, false)]
    [InlineData("themselves", true, true)]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersPlacesShowToWhoeverMaySeeThemAndTheirNumbersToNobodyElse(string who, bool places,
        bool numbers)
    {
        var hidden = Player("PlayerTwentyTwo", 900, isPublic: false);
        CountedAlot(hidden);
        var viewer = who switch
        {
            "visitor" => null,
            "themselves" => hidden,
            _ => Player("PlayerTwentyThree")
        };
        if (who == "the player who rivals them") GivenRivals(viewer!, hidden);
        if (who == "a member of their community") GivenCommunity(Crew, hidden, viewer!);
        SignIn(viewer);

        var standings = await Standings(hidden);

        Assert.Equal(places, standings.Boards.Count > 0);
        Assert.Equal(numbers, standings.InNumbers != null);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "PLAYER-001")]
    [Trait("Verifies", "PLAYER-017")]
    public async Task WithNoPlayOnlyYourOwnPageHasTheNumbersEvenWhenNothingOfYoursIsStored(MixEnum mix)
    {
        var withRecordsAlone = Player("PlayerTwentySix", 900);
        Counted(withRecordsAlone, PlayerNumberKind.PerfectGames, 2);
        Counted(withRecordsAlone, PlayerNumberKind.Plays, 0);
        var withNothing = new UserBuilder().WithName("PlayerNothing").Build();

        SignIn(Player("PlayerElse"));
        Assert.Null((await Standings(withRecordsAlone, mix)).InNumbers);
        Assert.Null((await Standings(withNothing, mix)).InNumbers);

        SignIn(withRecordsAlone);
        var numbers = (await Standings(withRecordsAlone, mix)).InNumbers!.Numbers;
        Assert.Equal(new PlayerPlace(LeaderboardKind.PerfectGames, 1, 1, 2),
            numbers.Single(n => n.Board == LeaderboardKind.PerfectGames));
        Assert.Equal(LeaderboardKinds.NumbersOn(mix), numbers.Select(n => n.Board));

        SignIn(withNothing);
        var nothing = (await Standings(withNothing, mix)).InNumbers!;
        Assert.All(nothing.Numbers, n => Assert.Equal(((int?)null, 0d), (n.Place, n.Figure)));
        Assert.Equal(new NumberFigures(), nothing.Figures);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.RiseArcade, false)]
    [InlineData(MixEnum.XX, false)]
    public void AMixSaysWhetherItHasTheCoOpBoard(MixEnum mix, bool has)
    {
        Assert.Equal(has, mix.HasBoard(LeaderboardKind.CoOp));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-016")]
    public async Task YourOwnFigureStandsBesideTheirsOnSomebodyElsesPageAlone()
    {
        var you = Player("PlayerTwentyFour");
        var them = Player("PlayerTwentyFive");
        Counted(you, PlayerNumberKind.Plays, 1_204);
        Counted(them, PlayerNumberKind.Plays, 2_427);

        async Task<(double, double?)> PlaysOf(User player) =>
            (await Standings(player)).InNumbers!.Numbers.Where(n => n.Board == LeaderboardKind.Plays)
            .Select(n => (n.Figure, n.Yours)).Single();

        SignIn(you);
        Assert.Equal((2_427, 1_204), await PlaysOf(them));
        Assert.Equal((1_204, null), await PlaysOf(you));

        SignIn(Player("PlayerWithNothing"));
        Assert.Equal((2_427, 0), await PlaysOf(them));

        SignIn(null);
        Assert.Equal((2_427, null), await PlaysOf(them));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 984_698, 302, PhoenixLetterGrade.SSPlus)]
    [InlineData(MixEnum.Rise, 969_435, 565, PhoenixLetterGrade.SS)]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task EachFactNamesItsChartOrItsDay(MixEnum mix, int score, int pointsShort, PhoenixLetterGrade grade)
    {
        var player = Player("PlayerTwentyOne");
        var charts = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        Counted(player, PlayerNumberKind.Plays, 100);
        Counted(player, PlayerNumberKind.MostPlayedChart, 38, 38, charts[0]);
        Counted(player, PlayerNumberKind.RarestPass, 3, null, charts[1]);
        Counted(player, PlayerNumberKind.BestChartPlacement, 3, 7, charts[1]);
        Counted(player, PlayerNumberKind.PadAndKeyboard, 29_333, null, charts[2]);
        Counted(player, PlayerNumberKind.ClosestCall, score, null, charts[3]);
        Counted(player, PlayerNumberKind.BiggestJump, 84_210, null, charts[4]);
        Counted(player, PlayerNumberKind.BiggestDay, new DateOnly(2026, 10, 17).DayNumber, 43);

        var figures = (await Standings(player, mix)).InNumbers!.Figures;

        Assert.Equal(new ChartFact(charts[0], 38), figures.MostPlayedChart);
        Assert.Equal(mix == MixEnum.Rise ? null : new ChartFact(charts[1], 3), figures.RarestPass);
        Assert.Equal(mix == MixEnum.Rise ? new PlacementFact(charts[1], 3, 7) : null, figures.BestChartPlacement);
        Assert.Null(figures.PadAndKeyboard);
        Assert.Equal(new GradeFact(charts[3], pointsShort, grade), figures.ClosestCall);
        Assert.Equal(new ChartFact(charts[4], 84_210), figures.BiggestJump);
        Assert.Equal(new DayFact(new DateOnly(2026, 10, 17), 43), figures.BiggestDay);
        Assert.Equal(new ChartFact(charts[2], 29_333),
            (await Standings(player, MixEnum.RiseArcade)).InNumbers!.Figures.PadAndKeyboard);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task AFactHasNoBoardAndAPlayerWithNoneNamesNothing()
    {
        var player = Player("PlayerOne");
        Counted(player, PlayerNumberKind.Plays, 1);
        Counted(player, PlayerNumberKind.BiggestJump, 84_210, null, Guid.NewGuid());

        var standings = await Standings(player);

        Assert.Empty(standings.Boards);
        Assert.Equal(1, (await Board(LeaderboardKind.Plays)).Players);
        Assert.Null(standings.InNumbers!.Figures.MostPlayedChart);
        Assert.Null(standings.InNumbers.Figures.ClosestCall);
        Assert.Null(standings.InNumbers.Figures.BiggestDay);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "PLAYER-015")]
    public async Task APlayersPageAsksForExactlyWhatOneBoardDoes(MixEnum mix)
    {
        var player = OnEveryBoard("PlayerOne", 900);
        SignIn(player);
        var ports = new Mock[] { _charts, _communities, _numbers, _mondays, _entries, _ratings, _rivals, _scores, _users };
        await Board(mix: mix);
        foreach (var port in ports) port.Invocations.Clear();

        await Board(mix: mix);
        var byABoardReadThisMinute = ports.Select(p => p.Invocations.Count).ToArray();
        foreach (var port in ports) port.Invocations.Clear();
        await Standings(player, mix);

        Assert.Equal(byABoardReadThisMinute, ports.Select(p => p.Invocations.Count));
        Assert.All(new[] { _numbers.Invocations, _ratings.Invocations, _users.Invocations }, Assert.Empty);
    }
}
