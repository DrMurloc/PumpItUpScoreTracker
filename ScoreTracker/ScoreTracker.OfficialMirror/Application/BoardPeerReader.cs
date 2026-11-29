using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using DomainUser = ScoreTracker.Domain.Models.User;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class BoardPeerReader
{
    private static readonly TimeSpan QualifiedTtl = TimeSpan.FromHours(12);

    private static readonly TimeSpan PreparedTtl = TimeSpan.FromMinutes(5);

    private readonly BoardScoreStore _board;
    private readonly IMemoryCache _cache;
    private readonly IOfficialSnapshotRepository _snapshots;
    private readonly IUserReader _users;

    public BoardPeerReader(IOfficialSnapshotRepository snapshots, IUserReader users, IMemoryCache cache,
        BoardScoreStore board)
    {
        _snapshots = snapshots;
        _users = users;
        _cache = cache;
        _board = board;
    }

    public static string BoardNameFor(PumbilityPool pool)
    {
        return pool switch
        {
            PumbilityPool.Singles => PumbilityBoards.Singles,
            PumbilityPool.Doubles => PumbilityBoards.Doubles,
            _ => PumbilityBoards.Combined
        };
    }

    private static PumbilityPool PoolOf(ChartType chartType)
    {
        return chartType switch
        {
            ChartType.Single => PumbilityPool.Singles,
            ChartType.Double => PumbilityPool.Doubles,
            _ => PumbilityPool.Total
        };
    }

    private static string Normalise(string tag)
    {
        return tag.Replace(" ", string.Empty);
    }

    public async Task<BoardPeerGroupReading?> GetBoardPeers(MixEnum mix, ChartType chartType, double minimumPool,
        double maximumPool, Guid? viewerAccountId, CancellationToken cancellationToken)
    {
        if (minimumPool > maximumPool) return null;

        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;
        var asOf = latest.CompletedAt.Value;

        var prepared = await PreparedPeers(mix, PoolOf(chartType), latest.Id, cancellationToken);
        return new BoardPeerGroupReading(asOf, prepared
            .Where(p => viewerAccountId == null || p.Account != viewerAccountId)
            .Where(p => p.Reading.Pool >= minimumPool && p.Reading.Pool <= maximumPool)
            .Select(p => p.Reading)
            .ToArray());
    }

    public async Task<BoardPeerGroupReading?> GetBoardBand(MixEnum mix, PumbilityPool pool, double floor,
        double? ceiling, CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;

        var prepared = await PreparedPeers(mix, pool, latest.Id, cancellationToken);
        return new BoardPeerGroupReading(latest.CompletedAt.Value, prepared
            .Where(p => p.Account == null)
            .Where(p => p.Reading.Pool >= floor && (ceiling is not { } top || p.Reading.Pool < top))
            .Select(p => p.Reading)
            .ToArray());
    }

    private sealed record PreparedPeer(BoardPeerReading Reading, Guid? Account);

    private async Task<IReadOnlyList<PreparedPeer>> PreparedPeers(MixEnum mix, PumbilityPool pool,
        int snapshotId, CancellationToken cancellationToken)
    {
        var key = CacheKeys.Mix(nameof(BoardPeerReader), mix, "Prepared", pool, snapshotId);
        if (_cache.TryGetValue(key, out IReadOnlyList<PreparedPeer>? cached) && cached != null) return cached;

        var boardName = BoardNameFor(pool);
        var board = (await _snapshots.GetBoards(mix, cancellationToken))
            .FirstOrDefault(b => b.LeaderboardType == LeaderboardTypes.Rating && b.Name == boardName);
        if (board == null) return Empty(key);

        var everyone = await _snapshots.GetBoardPlacements(snapshotId, board.Id,
            PlacementScope.OfficialOnly, cancellationToken);

        var qualified = await QualifiedPlayers(mix, pool, snapshotId, everyone, cancellationToken);

        var rows = everyone.Where(p => qualified.Contains(p.PlayerId)).ToArray();
        if (rows.Length == 0) return Empty(key);

        var players = (await _snapshots.GetPlayersByIds(rows.Select(r => r.PlayerId).Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(p => p.Id);

        var claimable = rows.Where(r => players.ContainsKey(r.PlayerId))
            .Select(r => (Row: r, Player: players[r.PlayerId]))
            .ToArray();

        var accounts = await ResolveAccounts(claimable.Select(c => c.Player).ToArray(), cancellationToken);

        var peers = claimable
            .GroupBy(c => accounts.TryGetValue(c.Player.Id, out var account)
                ? account.Id.ToString()
                : $"board:{c.Player.Id}")
            .Select(g =>
            {
                var best = g.OrderByDescending(c => c.Row.Score).ThenBy(c => c.Player.Id).First();
                accounts.TryGetValue(best.Player.Id, out var account);
                return new PreparedPeer(new BoardPeerReading(
                    g.OrderByDescending(c => c.Row.Score).Select(c => c.Player.Id).ToArray(),
                    best.Player.Username,
                    (double)best.Row.Score,
                    account is { IsPublic: true } ? account.Id : null), account?.Id);
            })
            .ToArray();

        _cache.Set(key, (IReadOnlyList<PreparedPeer>)peers, PreparedTtl);
        return peers;
    }

    private IReadOnlyList<PreparedPeer> Empty(string key)
    {
        var none = (IReadOnlyList<PreparedPeer>)Array.Empty<PreparedPeer>();
        _cache.Set(key, none, PreparedTtl);
        return none;
    }

    private async Task<IReadOnlySet<int>> QualifiedPlayers(MixEnum mix, PumbilityPool pool, int snapshotId,
        IReadOnlyList<PlacementRow> everyone, CancellationToken cancellationToken)
    {
        var key = CacheKeys.Mix(nameof(BoardPeerReader), mix, "Qualified", pool, snapshotId);
        if (_cache.TryGetValue(key, out IReadOnlySet<int>? cached) && cached != null) return cached;

        var priced = (await PricedRows(mix, pool, snapshotId,
                everyone.Select(p => p.PlayerId).Distinct().ToArray(), cancellationToken))
            .GroupBy(r => r.PlayerId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        var qualified = everyone
            .Where(row => priced.TryGetValue(row.PlayerId, out var theirs)
                          && BoardPoolCheck.Confirms(
                              BoardPoolCheck.Rebuild(theirs.Select(r => (r.Type, r.Level, r.Score))),
                              (double)row.Score))
            .Select(row => row.PlayerId)
            .ToHashSet();

        _cache.Set(key, (IReadOnlySet<int>)qualified, QualifiedTtl);
        return qualified;
    }

    private async Task<IReadOnlyList<(int PlayerId, ChartType Type, int Level, int Score)>> PricedRows(MixEnum mix,
        PumbilityPool pool, int snapshotId, IReadOnlyCollection<int> playerIds, CancellationToken cancellationToken)
    {
        var types = pool switch
        {
            PumbilityPool.Singles => new[] { ChartType.Single },
            PumbilityPool.Doubles => new[] { ChartType.Double },
            _ => new[] { ChartType.Single, ChartType.Double }
        };
        var rows = new List<(int PlayerId, ChartType Type, int Level, int Score)>();
        foreach (var type in types)
            rows.AddRange((await _board.InLevelRange(mix, snapshotId, type, playerIds,
                    PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, cancellationToken))
                .Select(r => (r.PlayerId, type, r.Level, r.Score)));
        return rows;
    }

    private async Task<Dictionary<int, DomainUser>> ResolveAccounts(
        IReadOnlyCollection<PlayerDimension> players, CancellationToken cancellationToken)
    {
        var byPlayer = new Dictionary<int, DomainUser>();

        var linked = players.Where(p => p.UserId != null).ToArray();
        var unlinked = players.Where(p => p.UserId == null).ToArray();

        var found = new List<DomainUser>();
        if (linked.Length > 0)
            found.AddRange(await _users.GetUsers(linked.Select(p => p.UserId!.Value).Distinct(), cancellationToken));
        if (unlinked.Length > 0)
            found.AddRange(await _users.GetUsersByGameTags(
                unlinked.Select(p => p.Username).Distinct().ToArray(), cancellationToken));

        var byId = found.GroupBy(u => u.Id).ToDictionary(g => g.Key, g => g.First());
        var byTag = found
            .Where(u => u.GameTag != null)
            .GroupBy(u => Normalise(u.GameTag!.Value.ToString()), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(u => u.Id).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var player in players)
        {
            if (player.UserId != null && byId.TryGetValue(player.UserId.Value, out var linkedUser))
            {
                byPlayer[player.Id] = linkedUser;
                continue;
            }

            if (byTag.TryGetValue(Normalise(player.Username), out var taggedUser))
                byPlayer[player.Id] = taggedUser;
        }

        return byPlayer;
    }

    public async Task<IReadOnlyList<BoardScoreReading>> GetBoardScores(MixEnum mix, ChartType chartType,
        IReadOnlyCollection<int> boardPlayerIds, int minimumLevel, int maximumLevel,
        CancellationToken cancellationToken)
    {
        if (boardPlayerIds.Count == 0 || minimumLevel > maximumLevel)
            return Array.Empty<BoardScoreReading>();

        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest == null) return Array.Empty<BoardScoreReading>();

        var rows = await _board.InLevelRange(mix, latest.Id, chartType, boardPlayerIds, minimumLevel,
            maximumLevel, cancellationToken);

        return rows.Select(r => new BoardScoreReading(r.PlayerId, r.ChartId, r.Level, r.Score)).ToArray();
    }

    public async Task<IReadOnlySet<Guid>> GetChartsWithBoards(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _snapshots.GetBoards(mix, cancellationToken))
            .Where(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartId != null)
            .Select(b => b.ChartId!.Value)
            .ToHashSet();
    }

    public async Task<IReadOnlyDictionary<Guid, OfficialChartRanking>> GetChartRankings(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest?.CompletedAt == null) return new Dictionary<Guid, OfficialChartRanking>();

        var key = CacheKeys.Mix(nameof(BoardPeerReader), mix, "ChartRankings", latest.Id);
        if (_cache.TryGetValue(key, out IReadOnlyDictionary<Guid, OfficialChartRanking>? cached) && cached != null)
            return cached;

        var rankings = (await _snapshots.GetChartBoardDepths(latest.Id, PlacementScope.OfficialOnly,
                cancellationToken))
            .GroupBy(board => board.ChartId)
            .ToDictionary(chart => chart.Key, chart =>
            {
                var fullest = chart.OrderByDescending(board => board.Places).ThenBy(board => board.LeaderboardId)
                    .First();
                return new OfficialChartRanking(fullest.Places, (int)fullest.Lowest);
            });

        _cache.Set(key, (IReadOnlyDictionary<Guid, OfficialChartRanking>)rankings, QualifiedTtl);
        return rankings;
    }

    public async Task<BoardScoreReadings> GetBoardScoresOn(MixEnum mix,
        IReadOnlyCollection<int> boardPlayerIds, IReadOnlyCollection<Guid> chartIds,
        CancellationToken cancellationToken)
    {
        if (boardPlayerIds.Count == 0 || chartIds.Count == 0) return BoardScoreReadings.None;

        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest?.CompletedAt == null) return BoardScoreReadings.None;

        var owner = await Owners(mix, latest.Id, boardPlayerIds, cancellationToken);
        var rows = await _board.OnCharts(mix, latest.Id, owner.Keys.ToArray(), chartIds, cancellationToken);

        var best = new Dictionary<(int Player, Guid Chart), BoardScoreReading>();
        foreach (var row in rows)
        {
            var asked = owner[row.PlayerId];
            var key = (asked, row.ChartId);
            if (best.TryGetValue(key, out var held) && held.Score >= row.Score) continue;
            best[key] = new BoardScoreReading(asked, row.ChartId, row.Level, row.Score);
        }

        return new BoardScoreReadings(latest.CompletedAt.Value, best.Values.ToArray());
    }

    private async Task<IReadOnlyDictionary<int, int>> Owners(MixEnum mix, int snapshotId,
        IReadOnlyCollection<int> boardPlayerIds, CancellationToken cancellationToken)
    {
        var folds = new List<PreparedPeer>();
        foreach (var pool in new[] { PumbilityPool.Singles, PumbilityPool.Doubles })
            folds.AddRange(await PreparedPeers(mix, pool, snapshotId, cancellationToken));

        var siblings = new Dictionary<int, int[]>();
        foreach (var fold in folds.Where(f => f.Reading.BoardPlayerIds.Count > 1))
        foreach (var id in fold.Reading.BoardPlayerIds)
            siblings[id] = fold.Reading.BoardPlayerIds.ToArray();

        var owner = new Dictionary<int, int>();
        foreach (var asked in boardPlayerIds.Distinct())
        foreach (var id in siblings.TryGetValue(asked, out var all) ? all : new[] { asked })
            owner[id] = asked;

        return owner;
    }
}
