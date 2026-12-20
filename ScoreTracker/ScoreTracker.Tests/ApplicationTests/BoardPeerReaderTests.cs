using ScoreTracker.Domain.Models.Titles.Phoenix2;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class BoardPeerReaderTests
{
    private const int BoardId = 7;
    private const int SealedWeek = 17;
    private static readonly DateTimeOffset SweptAt = new(2026, 8, 30, 17, 13, 0, TimeSpan.Zero);

    private readonly Mock<IOfficialSnapshotRepository> _snapshots = new();
    private readonly Mock<IUserReader> _users = new();

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    private BoardPeerReader Subject =>
        new(_snapshots.Object, _users.Object, _cache, new BoardScoreStore(_snapshots.Object));

    private void Board(params PlacementRow[] rows)
    {
        _snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(SealedWeek, SweptAt, SweptAt, false, "Sealed", 0, 0, 0, null));
        _snapshots.Setup(s => s.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(BoardId, LeaderboardTypes.Rating, PumbilityBoards.Singles, null, null, null)
            });
        _snapshots.Setup(s => s.GetBoardPlacements(SealedWeek, BoardId, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
    }

    private void Players(params PlayerDimension[] players)
    {
        _snapshots.Setup(s => s.GetPlayersByIds(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(players);
        Scores(players.SelectMany(p => Enumerable.Range(0, 50)
                .Select(i => new PlayerChartScoreRow(p.Id, Guid.NewGuid(), 26, 1_000_000)))
            .ToArray());
    }

    private void Scores(params PlayerChartScoreRow[] rows)
    {
        _snapshots.Setup(s => s.GetChartScoresIn(SealedWeek, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows
                .Select(r => new BoardChartScoreRow(r.PlayerId, r.ChartId, r.Level, r.Score,
                    ChartType.Single))
                .ToArray());
    }

    private void Accounts(params User[] accounts)
    {
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                accounts.Where(a => ids.Contains(a.Id)).ToArray());
        _users.Setup(u => u.GetUsersByGameTags(It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<string> tags, CancellationToken _) =>
            {
                var wanted = tags.Select(t => t.Replace(" ", string.Empty))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                return accounts.Where(a => a.GameTag != null
                                           && wanted.Contains(a.GameTag.Value.ToString()
                                               .Replace(" ", string.Empty))).ToArray();
            });
    }

    private static User Account(Guid id, string name, string? gameTag, bool isPublic)
    {
        return new User(id, name, isPublic, gameTag == null ? null : (Name)gameTag,
            new Uri("https://piuimages.arroweclip.se/a.png"), null);
    }

    private static PlacementRow Row(int playerId, decimal pool)
    {
        return new PlacementRow(BoardId, playerId, playerId, pool);
    }

    private static PlayerDimension Player(int id, string username, Guid? userId = null)
    {
        return new PlayerDimension(id, username, null, userId, SweptAt);
    }

    private Task<BoardPeerGroupReading?> Read(double min = 18_700, double max = 19_450)
    {
        return Subject.GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, min, max, null, CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task YourOwnRowIsNeverOfferedBackToYouEvenWhenYourAccountIsPrivate()
    {
        var me = Guid.NewGuid();
        Board(Row(1, 18_900m), Row(2, 18_950m));
        Players(Player(1, "VIEWER#0001", me), Player(2, "STRANGER#0002"));
        Accounts(Account(me, "Viewer", "VIEWER#0001", false));

        var group = await Subject.GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, 18_700, 19_450, me,
            CancellationToken.None);

        Assert.Equal("STRANGER#0002", Assert.Single(group!.Peers).Tag);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task YourOwnRowIsNeverOfferedBackToYouWhenYourAccountIsPublicEither()
    {
        var me = Guid.NewGuid();
        Board(Row(1, 18_900m));
        Players(Player(1, "VIEWER#0001", me));
        Accounts(Account(me, "Viewer", "VIEWER#0001", true));

        var group = await Subject.GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, 18_700, 19_450, me,
            CancellationToken.None);

        Assert.Empty(group!.Peers);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task NoViewerMeansNobodyIsFilteredOut()
    {
        var someone = Guid.NewGuid();
        Board(Row(1, 18_900m));
        Players(Player(1, "VIEWER#0001", someone));
        Accounts(Account(someone, "Viewer", "VIEWER#0001", false));

        var group = await Read();

        Assert.Equal("VIEWER#0001", Assert.Single(group!.Peers).Tag);
    }

    [Fact]
    [Trait("Verifies", "PEERS-008")]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task APassUnderAnOldTagCountsForThePersonWhoSetIt()
    {
        var chartId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var players = new[] { Player(1, "NEWNAME#0001", userId), Player(2, "OLDNAME#0002", userId) };
        Board(Row(1, 18_900m), Row(2, 18_400m));
        Players(players);
        Accounts(Account(userId, "Renamed", "NEWNAME#0001", true));
        Scores(players.SelectMany(p => Enumerable.Range(0, 50)
                .Select(_ => new PlayerChartScoreRow(p.Id, Guid.NewGuid(), 26, 1_000_000)))
            .Append(new PlayerChartScoreRow(2, chartId, 23, 991_000))
            .ToArray());

        var scores = await Subject.GetBoardScoresOn(MixEnum.Phoenix2, new[] { 1 }, new[] { chartId },
            CancellationToken.None);

        var row = Assert.Single(scores.Scores);
        Assert.Equal(1, row.BoardPlayerId);
        Assert.Equal(991_000, row.Score);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task PeersAreJudgedOnTheLatestSealedWeekAlone()
    {
        Board(Row(1, 18_900m));
        Players(Player(1, "CHANGWONHAM#1539"));
        Accounts();

        Assert.Single((await Read())!.Peers);

        _snapshots.Verify(s => s.GetChartScoresIn(SealedWeek, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>()), Times.Once);
        _snapshots.Verify(s => s.GetChartScoresIn(It.Is<int>(week => week != SealedWeek),
            It.IsAny<PlacementScope>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ANewlySealedWeekIsReadTheMomentTheReaderSeesIt()
    {
        Board(Row(1, 18_900m));
        Players(Player(1, "CHANGWONHAM#1539"));
        Accounts();
        var store = new BoardScoreStore(_snapshots.Object);
        Assert.Single((await new BoardPeerReader(_snapshots.Object, _users.Object, _cache, store)
            .GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, 18_700, 19_450, null, CancellationToken.None))!.Peers);

        const int nextWeek = SealedWeek + 1;
        _snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(nextWeek, SweptAt.AddDays(7), SweptAt.AddDays(7), false, "Sealed", 0, 0, 0,
                null));
        _snapshots.Setup(s => s.GetBoardPlacements(nextWeek, BoardId, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Row(1, 18_900m) });
        _snapshots.Setup(s => s.GetChartScoresIn(nextWeek, PlacementScope.OfficialOnly, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 50)
                .Select(_ => new BoardChartScoreRow(1, Guid.NewGuid(), 26, 1_000_000, ChartType.Single)).ToArray());
        _snapshots.Setup(s => s.GetChartScoresIn(SealedWeek, PlacementScope.OfficialOnly, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BoardChartScoreRow>());

        var group = await new BoardPeerReader(_snapshots.Object, _users.Object, _cache, store)
            .GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, 18_700, 19_450, null, CancellationToken.None);

        Assert.Single(group!.Peers);
        _snapshots.Verify(s => s.GetChartScoresIn(nextWeek, PlacementScope.OfficialOnly,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task APlayerWithNoAccountIsABoardPeer()
    {
        Board(Row(1, 18_900m));
        Players(Player(1, "CHANGWONHAM#1539"));
        Accounts();

        var group = await Read();

        var peer = Assert.Single(group!.Peers);
        Assert.Equal("CHANGWONHAM#1539", peer.Tag);
        Assert.Null(peer.AccountId);
        Assert.Equal(new[] { 1 }, peer.BoardPlayerIds);
        Assert.Equal(SweptAt, group.AsOf);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task ALinkedPublicAccountIsReportedAsThatAccount()
    {
        var userId = Guid.NewGuid();
        Board(Row(1, 18_900m));
        Players(Player(1, "SUNMU#7646", userId));
        Accounts(Account(userId, "SUNMU #7646", "SUNMU #7646", true));

        var group = await Read();

        Assert.Equal(userId, Assert.Single(group!.Peers).AccountId);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task AGameTagFindsAnAccountTheLinkColumnNeverCaught()
    {
        var userId = Guid.NewGuid();
        Board(Row(1, 18_900m));
        Players(Player(1, "HARRYXD#8987"));
        Accounts(Account(userId, "rodrigo villagra", "HARRYXD #8987", true));

        var group = await Read();

        Assert.Equal(userId, Assert.Single(group!.Peers).AccountId);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task APrivateAccountIsReportedAsABoardPlayer()
    {
        var userId = Guid.NewGuid();
        Board(Row(1, 18_900m));
        Players(Player(1, "SEBASLPB#1643", userId));
        Accounts(Account(userId, "SEBAS #2808", "SEBASLPB #1643", false));

        var group = await Read();

        var peer = Assert.Single(group!.Peers);
        Assert.Null(peer.AccountId);
        Assert.Equal("SEBASLPB#1643", peer.Tag);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task TwoRowsForOneAccountAreOnePeerCarryingBothIds()
    {
        var userId = Guid.NewGuid();
        Board(Row(1, 18_800m), Row(2, 19_100m));
        Players(Player(1, "EUPHO#5163", userId), Player(2, "EUPHO#6352", userId));
        Accounts(Account(userId, "Eupho", "EUPHO #6352", true));

        var group = await Read();

        var peer = Assert.Single(group!.Peers);
        Assert.Equal(new[] { 2, 1 }, peer.BoardPlayerIds);
        Assert.Equal("EUPHO#6352", peer.Tag);
        Assert.Equal(19_100d, peer.Pool);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-019")]
    public async Task ATagTwoAccountsClaimResolvesToNeither()
    {
        Board(Row(1, 18_900m));
        Players(Player(1, "TWINS#0001"));
        Accounts(Account(Guid.NewGuid(), "one", "TWINS #0001", true),
            Account(Guid.NewGuid(), "two", "TWINS #0001", true));

        var group = await Read();

        Assert.Null(Assert.Single(group!.Peers).AccountId);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task PoolsOutsideTheWindowAreNotPeers()
    {
        Board(Row(1, 18_600m), Row(2, 18_900m), Row(3, 19_600m));
        Players(Player(1, "LOW#1"), Player(2, "IN#2"), Player(3, "HIGH#3"));
        Accounts();

        var group = await Read();

        Assert.Equal("IN#2", Assert.Single(group!.Peers).Tag);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task APlayerWhoseFiftyWeCannotRebuildIsNotAPeer()
    {
        Board(Row(1, 18_900m), Row(2, 18_950m));
        Players(Player(1, "SEEN#1"), Player(2, "THIN#2"));
        Accounts();
        Scores(Enumerable.Range(0, 50)
            .Select(_ => new PlayerChartScoreRow(1, Guid.NewGuid(), 26, 1_000_000))
            .Concat(Enumerable.Range(0, 6)
                .Select(_ => new PlayerChartScoreRow(2, Guid.NewGuid(), 26, 1_000_000)))
            .ToArray());

        var group = await Read();

        Assert.Equal("SEEN#1", Assert.Single(group!.Peers).Tag);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task AMixWithNoPerTypeBoardHasNoBoardPeersRatherThanNoAnswer()
    {
        _snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(16, SweptAt, SweptAt, false, "Sealed", 0, 0, 0, null));
        _snapshots.Setup(s => s.GetBoards(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(1, LeaderboardTypes.Rating, PumbilityBoards.Combined, null, null, null)
            });

        var group = await Subject.GetBoardPeers(MixEnum.Phoenix, ChartType.Single, 0, 30_000, null,
            CancellationToken.None);

        Assert.NotNull(group);
        Assert.Empty(group!.Peers);
    }

    [Fact]
    public async Task TheChartsWithBoardsAreEveryChartBoardAndNoRatingBoard()
    {
        var ranked = Guid.NewGuid();
        var alsoRanked = Guid.NewGuid();
        _snapshots.Setup(s => s.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(1, LeaderboardTypes.Rating, PumbilityBoards.Combined, null, null, null),
                new BoardDimension(2, LeaderboardTypes.Chart, "Chart S21", ranked, "Single", 21),
                new BoardDimension(3, LeaderboardTypes.Chart, "Chart D23", alsoRanked, "Double", 23)
            });

        var charts = await Subject.GetChartsWithBoards(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(new[] { ranked, alsoRanked }.ToHashSet(), charts);
    }

    [Fact]
    public async Task EachChartRankingReadsItsFullestBoardInTheLatestSweep()
    {
        var renamed = Guid.NewGuid();
        var single = Guid.NewGuid();
        _snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(17, SweptAt, SweptAt, false, "Sealed", 0, 0, 0, null));
        _snapshots.Setup(s => s.GetChartBoardDepths(17, PlacementScope.OfficialOnly, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartBoardDepth(2, renamed, 4, 999_000.00m), new ChartBoardDepth(3, renamed, 300, 990_893.00m),
                new ChartBoardDepth(4, single, 155, 823_474.00m)
            });

        var rankings = await Subject.GetChartRankings(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(new OfficialChartRanking(300, 990_893), rankings[renamed]);
        Assert.Equal(new OfficialChartRanking(155, 823_474), rankings[single]);
    }

    [Fact]
    public async Task AMixThatHasNeverBeenSweptHasNoChartRankings()
    {
        _snapshots.Setup(s => s.GetLatestSealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnapshotRun?)null);

        Assert.Empty(await Subject.GetChartRankings(MixEnum.Phoenix2, CancellationToken.None));
        _snapshots.Verify(s => s.GetChartBoardDepths(It.IsAny<int>(), It.IsAny<PlacementScope>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task AMixThatHasNeverBeenSweptHasNoAnswerAtAll()
    {
        _snapshots.Setup(s => s.GetLatestSealed(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnapshotRun?)null);

        Assert.Null(await Read());
    }

    private void CombinedBoard(params PlacementRow[] rows)
    {
        _snapshots.Setup(s => s.GetLatestSealed(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SnapshotRun(SealedWeek, SweptAt, SweptAt, false, "Sealed", 0, 0, 0, null));
        _snapshots.Setup(s => s.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BoardDimension(BoardId, LeaderboardTypes.Rating, PumbilityBoards.Combined, null, null, null)
            });
        _snapshots.Setup(s => s.GetBoardPlacements(SealedWeek, BoardId, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
    }

    private void TypedScores(params BoardChartScoreRow[] rows)
    {
        _snapshots.Setup(s => s.GetChartScoresIn(SealedWeek, PlacementScope.OfficialOnly,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
    }

    private static BoardChartScoreRow Typed(int playerId, ChartType type)
    {
        return new BoardChartScoreRow(playerId, Guid.NewGuid(), 25, 995_000, type);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task ABandIsHalfOpenSoARowOnTheNextRungIsNotInIt()
    {
        Board(Row(1, 18_700m), Row(2, 18_899.99m), Row(3, 18_900m));
        Players(Player(1, "FLOOR#0001"), Player(2, "INSIDE#0002"), Player(3, "NEXTRUNG#0003"));
        Accounts();

        var band = await Subject.GetBoardBand(MixEnum.Phoenix2, PumbilityPool.Singles, 18_700, 18_900,
            CancellationToken.None);

        Assert.Equal(new[] { "FLOOR#0001", "INSIDE#0002" },
            band!.Peers.Select(p => p.Tag.ToString()).OrderBy(t => t).ToArray());
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task TheMergedBandCountsOnlyPlayersWhoseBothTypesRebuildToTheCombinedNumber()
    {
        CombinedBoard(Row(1, 17_650m), Row(2, 17_650m));
        Players(Player(1, "WHOLE#0001"), Player(2, "HALF#0002"));
        TypedScores(Enumerable.Range(0, 25).Select(_ => Typed(1, ChartType.Single))
            .Concat(Enumerable.Range(0, 25).Select(_ => Typed(1, ChartType.Double)))
            .Concat(Enumerable.Range(0, 25).Select(_ => Typed(2, ChartType.Single)))
            .ToArray());
        Accounts();

        var band = await Subject.GetBoardBand(MixEnum.Phoenix2, PumbilityPool.Total, 17_600, 17_800,
            CancellationToken.None);

        Assert.Equal("WHOLE#0001", Assert.Single(band!.Peers).Tag.ToString());
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task ABandLeavesOutEveryRowAnAccountClaims()
    {
        var publicAccount = Guid.NewGuid();
        var privateAccount = Guid.NewGuid();
        Board(Row(1, 18_800m), Row(2, 18_810m), Row(3, 18_820m));
        Players(Player(1, "PUBLIC#0001", publicAccount), Player(2, "PRIVATE#0002", privateAccount),
            Player(3, "NOBODY#0003"));
        Accounts(Account(publicAccount, "Public", "PUBLIC#0001", true),
            Account(privateAccount, "Private", "PRIVATE#0002", false));

        var band = await Subject.GetBoardBand(MixEnum.Phoenix2, PumbilityPool.Singles, 18_700, 18_900,
            CancellationToken.None);

        Assert.Equal("NOBODY#0003", Assert.Single(band!.Peers).Tag.ToString());
    }
}
