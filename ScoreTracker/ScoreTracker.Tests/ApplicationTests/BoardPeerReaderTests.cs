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

/// <summary>
///     Who a board row belongs to, and who therefore counts as one peer
///     (docs/design/pumbility-overhaul.md D61). Every case here is one the live data holds.
/// </summary>
public sealed class BoardPeerReaderTests
{
    private const int BoardId = 7;
    private const int SealedWeek = 17;
    private static readonly DateTimeOffset SweptAt = new(2026, 8, 30, 17, 13, 0, TimeSpan.Zero);

    private readonly Mock<IOfficialSnapshotRepository> _snapshots = new();
    private readonly Mock<IUserReader> _users = new();

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    // A fresh board store per subject: it holds the mirror whole, so one built before a stub
    // was set would answer from an empty snapshot rather than the rows the test wrote.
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
        // A fifty the mirror can plainly see, so the completeness check (D60) is not what any of
        // these cases is measuring. The one test that IS measuring it overrides this.
        Scores(players.SelectMany(p => Enumerable.Range(0, 50)
                .Select(i => new PlayerChartScoreRow(p.Id, Guid.NewGuid(), 26, 1_000_000)))
            .ToArray());
    }

    // The board store reads the sealed week whole and narrows in memory, so the stub is that
    // week's bulk read, and only that week's; singles because that is the board every case here is
    // priced against.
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

    /// <summary>
    ///     You are never one of your own peers (D31), and the board half had no way to honour it:
    ///     a private account is reported with no account named at all (D61), so a caller holding
    ///     only the reading cannot tell its own row from a stranger's — and the window is centred
    ///     on the viewer's own pool, which the board publishes for them, so their row is inside it
    ///     essentially always. Left alone they were counted as a peer, listed twice on the roster,
    ///     and told a peer had beaten them by their own score (bug check 2026-09-06).
    /// </summary>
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

    /// <summary>And a public account of the viewer's is refused by the same rule, not by luck.</summary>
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

    /// <summary>Nobody asking means nobody excluded: the read still answers for a caller with no viewer.</summary>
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

    /// <summary>
    ///     A person who renamed owns two rows, and the caller only ever names one of them — the row
    ///     their pool was read from. A pass they set under the other tag is theirs too: the
    ///     projection already counts it, and without this the standing beneath the projection did
    ///     not, so the two numbers on one card disagreed about who passed the chart (bug check
    ///     2026-09-06).
    /// </summary>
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
        // Both rows hold a fifty, and only the OLD one holds a pass on the chart under test.
        Scores(players.SelectMany(p => Enumerable.Range(0, 50)
                .Select(_ => new PlayerChartScoreRow(p.Id, Guid.NewGuid(), 26, 1_000_000)))
            .Append(new PlayerChartScoreRow(2, chartId, 23, 991_000))
            .ToArray());

        var scores = await Subject.GetBoardScoresOn(MixEnum.Phoenix2, new[] { 1 }, new[] { chartId },
            CancellationToken.None);

        var row = Assert.Single(scores.Scores);
        // Answered under the id that was asked about, so the caller can still recognise it.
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

    /// <summary>
    ///     The week a peer is judged on is the week the reader is reading. The store used to trust its
    ///     own idea of the current week for a minute, so right after a seal it could check the new
    ///     week's PUMBILITY board against the old week's chart rows and hold the answer for hours.
    /// </summary>
    [Fact]
    public async Task ANewlySealedWeekIsReadTheMomentTheReaderSeesIt()
    {
        Board(Row(1, 18_900m));
        Players(Player(1, "CHANGWONHAM#1539"));
        Accounts();
        var store = new BoardScoreStore(_snapshots.Object);
        Assert.Single((await new BoardPeerReader(_snapshots.Object, _users.Object, _cache, store)
            .GetBoardPeers(MixEnum.Phoenix2, ChartType.Single, 18_700, 19_450, null, CancellationToken.None))!.Peers);

        // The next week seals. The player's fifty is only in the new week's rows.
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
        // The site writes NAME #1234 and the board writes NAME#1234, so an exact compare finds
        // nothing at all — this is the case that made the tag pass necessary.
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
        // Player 2 places on a handful of charts, so a fifty cannot be built from what the mirror
        // holds and the shortfall against the board's own number is thousands, not hundreds.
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
                // A chart the sweep saw under a second board name, which holds a few stray rows.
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

    /// <summary>The week's scores with the type each row was published under, for the merged rebuild.</summary>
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

    /// <summary>
    ///     A band ends where the next rung's title begins (D68) — unlike the peer window beside it,
    ///     which is a distance from a pool and takes both ends.
    /// </summary>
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

    /// <summary>
    ///     The merged ladder reads the combined board, and a player counts there only when both
    ///     types rebuilt together reach the number it publishes (D60, D68). A mirror holding only
    ///     half of somebody's fifty falls short of a merged pool, which is the case that must not
    ///     count — and would have counted against a singles-only rebuild.
    /// </summary>
    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public async Task TheMergedBandCountsOnlyPlayersWhoseBothTypesRebuildToTheCombinedNumber()
    {
        CombinedBoard(Row(1, 17_650m), Row(2, 17_650m));
        Players(Player(1, "WHOLE#0001"), Player(2, "HALF#0002"));
        // One fifty across both types; the other only the singles half of one.
        TypedScores(Enumerable.Range(0, 25).Select(_ => Typed(1, ChartType.Single))
            .Concat(Enumerable.Range(0, 25).Select(_ => Typed(1, ChartType.Double)))
            .Concat(Enumerable.Range(0, 25).Select(_ => Typed(2, ChartType.Single)))
            .ToArray());
        Accounts();

        var band = await Subject.GetBoardBand(MixEnum.Phoenix2, PumbilityPool.Total, 17_600, 17_800,
            CancellationToken.None);

        Assert.Equal("WHOLE#0001", Assert.Single(band!.Peers).Tag.ToString());
    }

    /// <summary>
    ///     A band is a census, and everyone with an account is already in the ladder's own read of
    ///     the site — so a row the mirror can claim is left out, whether or not it may name the
    ///     account (D61, D68). The private one is the case that matters: the reading names nobody
    ///     for it, so a caller counting what comes back cannot tell it apart from a stranger and
    ///     would count that player once as themselves and again as a board player.
    /// </summary>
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
