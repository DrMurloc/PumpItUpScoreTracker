using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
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

public sealed class BoardAroundYouHandlerTests
{
    private const string Gap = "You aren't here for them";

    private static readonly Name Crew = Name.From("Example Crew");
    private static readonly Name Club = Name.From("Step Club");

    private readonly List<User> _players = new();
    private readonly List<PlayerStatsRecord> _ratings = new();
    private readonly List<LegacyScoreTotals> _legacy = new();
    private readonly Dictionary<Name, IReadOnlyList<Guid>> _communities = new();
    private readonly List<RivalEdge> _rivals = new();
    private readonly User _me = new UserBuilder().WithName("NIGHTJAR").WithIsPublic(false).Build();
    private readonly BoardAroundYouHandler _handler;

    public BoardAroundYouHandlerTests()
    {
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => _players.Where(p => ids.Contains(p.Id)).ToArray());
        var ratings = new Mock<IPlayerStatsReader>();
        ratings.Setup(r => r.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _ratings.Select(r => (r, new HardmodeTotals(0, 0, 0, 0, 0, 0))).ToArray());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetEveryonesLegacyTotals(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _legacy.ToArray());
        var numbers = new Mock<IPlayerNumberRepository>();
        numbers.Setup(n => n.GetNumbers(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<PlayerNumberKind>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid UserId, PlayerNumber Number)>().ToLookup(c => c.UserId, c => c.Number));
        var mondays = new Mock<ILeaderboardMondayRepository>();
        mondays.Setup(m => m.GetFigures(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<MondayFigure>().ToLookup(f => f.UserId));
        var entries = new Mock<IChallengeEntryReader>();
        entries.Setup(e => e.GetFirstBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(new FirstBoards(null, null));
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCoOpCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Chart>());
        var communities = new Mock<ICommunityReader>();
        communities.Setup(c => c.GetUserCommunityMembers(_me.Id, It.IsAny<CancellationToken>())).ReturnsAsync(() => _communities);
        var rivals = new Mock<IRivalRepository>();
        rivals.Setup(r => r.GetRivalsOwnedBy(_me.Id, It.IsAny<CancellationToken>())).ReturnsAsync(() => _rivals.ToArray());
        var clock = Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == DateTimeOffset.UtcNow);

        _handler = new BoardAroundYouHandler(
            new MixStandingsReader(ratings.Object, scores.Object, numbers.Object, mondays.Object, entries.Object, charts.Object, users.Object,
                new MemoryCache(new MemoryCacheOptions()), clock),
            new PlayerVisibilityReader(communities.Object, rivals.Object), Mock.Of<ICurrentUserAccessor>(u => u.IsLoggedIn && u.User == _me));
    }

    private User On(User player, double pumbility)
    {
        _players.Add(player);
        _ratings.Add(new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(pumbility).WithPasses(0).Build());
        return player;
    }

    private User Player(string name, double pumbility, bool isPublic = true)
    {
        return On(new UserBuilder().WithName(name).WithIsPublic(isPublic).Build(), pumbility);
    }

    private void Together(Name community, params User[] members)
    {
        _communities[community] = members.Append(_me).Select(m => m.Id).ToArray();
    }

    private Task<BoardAroundYou> Board(BorrowedEyes eyes, bool isPublic = false, MixEnum mix = MixEnum.Phoenix2)
    {
        return _handler.Handle(new GetBoardAroundYouQuery(mix, eyes, isPublic), CancellationToken.None);
    }

    private string[] Read(BoardAroundYou board)
    {
        return board.Above.Select(Row).Append(board.SeesYou ? $"{board.Place?.ToString() ?? "-"} {_me.Name}" : Gap)
            .Concat(board.Below.Select(Row)).ToArray();

        static string Row(LeaderboardRow row)
        {
            return $"{row.Place} {row.Player.Name}";
        }
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task NobodyIsNamedWhoThePlayerMayNotSeeWhoeversEyesAreBorrowedAndThePlaceIsThatViewers()
    {
        Player("Public first", 900);
        Player("Private stranger", 850, isPublic: false);
        var member = Player("Private member", 800, isPublic: false);
        var rival = Player("Private rival", 750, isPublic: false);
        On(_me, 700);
        var another = Player("Private member of the club", 690, isPublic: false);
        Player("Private stranger below", 680, isPublic: false);
        Player("Public last", 600);
        Together(Crew, member);
        Together(Club, another);
        _rivals.Add(new RivalEdge(Guid.NewGuid(), _me.Id, rival.Id, null, DateTimeOffset.UtcNow));

        var (anyone, crew, club, you, stranger) = (await Board(BorrowedEyes.Anyone), await Board(BorrowedEyes.Of(Crew)), await Board(BorrowedEyes.Of(Club)),
            await Board(BorrowedEyes.You), await Board(BorrowedEyes.Of("Somebody else's crew")));

        Assert.Equal(new[] { "1 Public first", Gap, "2 Public last" }, Read(anyone));
        Assert.Equal(new[] { "1 Public first", "2 Private member", "3 NIGHTJAR", "4 Public last" }, Read(crew));
        Assert.Equal(new[] { "1 Public first", "2 NIGHTJAR", "3 Private member of the club", "4 Public last" }, Read(club));
        Assert.Equal(new[] { "2 Private member", "3 Private rival", "4 NIGHTJAR", "5 Private member of the club", "6 Public last" }, Read(you));
        Assert.Equal(Read(anyone), Read(stranger));
        Assert.All(new[] { anyone, crew, club, you }, board => Assert.Equal(new[] { Crew, Club }, board.Communities));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task TwoPlayersStandOnEachSideAndThePlayerBelowHasThePlaceOfSomebodyWhoIsNotSeen()
    {
        foreach (var (name, pumbility) in new[] { ("A", 900d), ("B", 800), ("C", 700), ("D", 700), ("E", 500), ("F", 400) }) Player(name, pumbility);
        On(_me, 700);

        Assert.Equal(new[] { "3 C", "3 D", "3 NIGHTJAR", "6 E", "7 F" }, Read(await Board(BorrowedEyes.Anyone, isPublic: true)));
        Assert.Equal(new[] { "3 C", "3 D", Gap, "5 E", "6 F" }, Read(await Board(BorrowedEyes.Anyone, isPublic: false)));
        Assert.Equal(new[] { "3 C", "3 D", "3 NIGHTJAR", "6 E", "7 F" }, Read(await Board(BorrowedEyes.You)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(null)]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task APlayerWithoutAPlaceStandsAtTheEndOfTheBoard(int? pumbility)
    {
        Player("A", 900);
        Player("B", 800);
        Player("C", 700);
        if (pumbility is { } figure) On(_me, figure);

        Assert.Equal(new[] { "2 B", "3 C", "- NIGHTJAR" }, Read(await Board(BorrowedEyes.You)));
        Assert.Equal(new[] { "2 B", "3 C", Gap }, Read(await Board(BorrowedEyes.Anyone)));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task AnOlderMixHasNetScoreWithItsCounts(MixEnum mix)
    {
        foreach (var (player, netScore) in new[] { (new UserBuilder().WithName("A").Build(), 9_000_000), (_me, 5_000_000), (new UserBuilder().WithName("B").Build(), 1_000_000) })
        {
            _players.Add(player);
            _legacy.Add(new LegacyScoreTotals(player.Id, netScore, 3, 4, 3, 30, 20, 10, 5));
        }

        var board = await Board(BorrowedEyes.You, mix: mix);

        Assert.Equal(new[] { "1 A", "2 NIGHTJAR", "3 B" }, Read(board));
        Assert.Equal((5_000_000, 30), (board.Yours.Legacy!.NetScore, board.Yours.Legacy.TripleS));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "ACCOUNT-024")]
    public async Task AMixWithPumbilityHasItsPumbilityBoard(MixEnum mix)
    {
        Player("A", 900.5);
        On(_me, 900.25);

        var board = await Board(BorrowedEyes.You, mix: mix);

        Assert.Equal(new[] { "1 A", "2 NIGHTJAR" }, Read(board));
        Assert.Equal(900.25, board.Yours.Pumbility);
    }
}
