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
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LeaderboardHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    private static readonly Name Crew = Name.From("Example Crew");

    private readonly Mock<ICommunityReader> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IPlayerNumberRepository> _numbers = new();
    private readonly Mock<IPlayerStatsReader> _ratings = new();
    private readonly Mock<IRivalRepository> _rivals = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IUserReader> _users = new();

    private readonly List<User> _players = new();
    private readonly List<PlayerStatsRecord> _rows = new();
    private readonly List<LegacyScoreTotals> _legacy = new();
    private readonly Dictionary<Guid, int> _coOpPasses = new();
    private readonly LeaderboardHandler _handler;
    private DateTimeOffset _now = Start;

    public LeaderboardHandlerTests()
    {
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                _players.Where(p => ids.Contains(p.Id)).ToArray());
        _ratings.Setup(r => r.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _rows.ToArray());
        _scores.Setup(s => s.GetEveryonesLegacyTotals(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _legacy.ToArray());
        _numbers.Setup(n => n.GetNumbers(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _coOpPasses.ToLookup(c => c.Key,
                c => new PlayerNumber(PlayerNumberKind.CoOpPasses, c.Value)));
        _communities.Setup(c => c.GetUserCommunityMembers(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, IReadOnlyList<Guid>>());
        _rivals.Setup(r => r.GetRivalsOwnedBy(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalEdge>());

        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => _now);
        var cacheClock = new Mock<ISystemClock>();
        cacheClock.SetupGet(c => c.UtcNow).Returns(() => _now);
        _handler = new LeaderboardHandler(
            new MixStandingsReader(_ratings.Object, _scores.Object, _numbers.Object, _users.Object,
                new MemoryCache(new MemoryCacheOptions { Clock = cacheClock.Object }), clock.Object),
            new PlayerVisibilityReader(_communities.Object, _rivals.Object), _currentUser.Object);
    }

    private User Player(string name, double pumbility = 0, bool isPublic = true, string? country = null,
        Func<PlayerStatsRecordBuilder, PlayerStatsRecordBuilder>? ratings = null)
    {
        var user = new UserBuilder().WithName(name).WithIsPublic(isPublic);
        if (country != null) user = user.WithCountry(country);
        var player = user.Build();
        _players.Add(player);
        var row = new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(pumbility);
        _rows.Add((ratings == null ? row : ratings(row)).Build());
        return player;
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
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "BOARDS-004")]
    public async Task AMixWithPumbilityOffersPumbilityFirstAndThenCompletion(MixEnum mix)
    {
        var page = await Board(LeaderboardKind.NetScore, mix: mix);

        Assert.Equal(new[]
        {
            LeaderboardKind.Pumbility, LeaderboardKind.SinglesPumbility, LeaderboardKind.DoublesPumbility,
            LeaderboardKind.Completion
        }, page.Boards);
        Assert.Equal(LeaderboardKind.Pumbility, page.Board);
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

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public async Task CompletionCountsSinglesAndDoublesAloneAndSharesTheTotalOverThem()
    {
        var counted = Player("PlayerTen", 1, ratings: r => r.WithTotalRating(91_240, 1_043).WithPasses(412));
        Player("PlayerEleven", 1, ratings: r => r.WithTotalRating(50_000).WithPasses(200));
        _coOpPasses[counted.Id] = 12;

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
}
