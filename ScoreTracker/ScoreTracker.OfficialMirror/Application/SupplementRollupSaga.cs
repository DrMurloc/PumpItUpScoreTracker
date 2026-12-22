using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class SupplementRollupSaga : IConsumer<RollUpSupplementedLeaderboardsCommand>,
    IConsumer<OfficialSnapshotSealedEvent>
{
    private const int UserChunk = 50;

    private readonly IOfficialSnapshotRepository _snapshots;
    private readonly IOfficialRecordRepository _records;
    private readonly IOfficialPlayerIdentityRepository _identity;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IScoreReader _scores;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IUserReader _users;
    private readonly IMemoryCache _cache;
    private readonly ILogger _logger;

    public SupplementRollupSaga(IOfficialSnapshotRepository snapshots, IOfficialRecordRepository records,
        IOfficialPlayerIdentityRepository identity, IScoreReader scores, IPlayerStatsReader playerStats,
        IUserReader users, IMemoryCache cache, IDateTimeOffsetAccessor dateTime,
        ILogger<SupplementRollupSaga> logger)
    {
        _snapshots = snapshots;
        _records = records;
        _identity = identity;
        _dateTime = dateTime;
        _scores = scores;
        _playerStats = playerStats;
        _users = users;
        _cache = cache;
        _logger = logger;
    }

    public Task Consume(ConsumeContext<RollUpSupplementedLeaderboardsCommand> context) =>
        RollUp(context.Message.Mix, context.CancellationToken);

    public Task Consume(ConsumeContext<OfficialSnapshotSealedEvent> context) =>
        RollUp(context.Message.Mix, context.CancellationToken);

    private async Task RollUp(MixEnum mix, CancellationToken ct)
    {
        var latest = await _snapshots.GetLatestSealed(mix, ct);
        if (latest == null)
        {
            _logger.LogInformation("No sealed {Mix} snapshot to supplement yet", mix);
            return;
        }

        var cohort = await Cohort(mix, ct);
        if (cohort.Count == 0)
        {
            _logger.LogInformation("No linked public {Mix} players to supplement with", mix);
            return;
        }

        var isBaseline = !await _snapshots.AnySupplemented(mix, ct);

        await _snapshots.DeleteSupplementedPlacements(latest.Id, ct);
        await _records.DeleteHighlights(latest.Id, true, ct);

        var boards = await _snapshots.GetBoards(mix, ct);
        var written = new List<PlacementRow>();
        written.AddRange(await ChartBoardRows(latest.Id, mix, boards, cohort, ct));
        written.AddRange(await RatingBoardRows(latest.Id, mix, boards, cohort, ct));

        _logger.LogInformation("{Mix} snapshot {SnapshotId}: writing {Rows} supplemented rows", mix, latest.Id,
            written.Count);
        await _snapshots.WritePlacements(latest.Id, written, ct);
        await ComputeHighlights(latest.Id, mix, boards, isBaseline, ct);
        EvictSnapshotCaches(mix, latest.Id);

        _logger.LogInformation(
            "{Mix} snapshot {SnapshotId}: {Rows} supplemented rows from {Players} linked public players",
            mix, latest.Id, written.Count, cohort.Count);
    }

    private async Task ComputeHighlights(int snapshotId, MixEnum mix, IReadOnlyList<BoardDimension> boards,
        bool isBaseline, CancellationToken ct)
    {
        const PlacementScope scope = PlacementScope.IncludingSupplemented;
        var previous = await _snapshots.GetSealedBefore(mix, snapshotId, ct);
        var current = SupplementMerge.MergedBoards(await _snapshots.GetPlacements(snapshotId, scope, ct));
        var previousPlacements = previous == null
            ? null
            : SupplementMerge.MergedBoards(await _snapshots.GetPlacements(previous.Id, scope, ct));
        var seen = isBaseline
            ? null
            : SeenPlayers.Combine(boards, previousPlacements, await _snapshots.GetSeenPlayerIds(mix, snapshotId, scope,
                SeenPlayers.ToCheck(boards, current, previousPlacements), ct));

        var input = new HighlightsInput(mix, snapshotId, isBaseline, boards, current, previousPlacements,
            Array.Empty<BoardRecordRow>(),
            Array.Empty<FolderRecordRow>(),
            CrossMixRecordHighs.Empty,
            seen,
            ScoringConfiguration.PumbilityScoring(mix, false),
            false);

        var result = HighlightsCalculator.Calculate(input);
        await _records.WriteHighlights(snapshotId, mix, result.Highlights, true, ct);
        _logger.LogInformation("{Mix} snapshot {SnapshotId}: {Count} supplemented highlights", mix, snapshotId,
            result.Highlights.Count);
    }

    private async Task<IReadOnlyDictionary<int, Guid>> Cohort(MixEnum mix, CancellationToken ct)
    {
        var activity = await _scores.GetVerifiedRecordActivity(mix, ct);
        if (activity.Count == 0) return new Dictionary<int, Guid>();

        var lastScored = activity.ToDictionary(a => a.UserId, a => a.LastRecordedAt);
        var claims = (await _users.GetUsers(lastScored.Keys, ct))
            .Where(u => u.IsPublic && u.GameTag != null && u.GameTag.Value.ToString().Trim().Length > 0)
            .Select(u => (Tag: u.GameTag!.Value.ToString(), UserId: u.Id))
            .GroupBy(c => c.Tag.Replace(" ", string.Empty), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(c => lastScored[c.UserId]).ThenBy(c => c.UserId).First())
            .ToArray();
        if (claims.Length == 0) return new Dictionary<int, Guid>();

        var players = await _identity.EnsureGameTagLinks(mix, claims, _dateTime.Now, ct);
        return players
            .Where(p => p.UserId != null)
            .GroupBy(p => p.UserId!.Value)
            .ToDictionary(g => g.First().Id, g => g.Key);
    }

    private async Task<IReadOnlyList<PlacementRow>> ChartBoardRows(int snapshotId, MixEnum mix,
        IReadOnlyList<BoardDimension> boards, IReadOnlyDictionary<int, Guid> cohort, CancellationToken ct)
    {
        var chartBoards = boards
            .Where(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartId != null)
            .GroupBy(b => b.ChartId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(b => b.Id).First());
        if (chartBoards.Count == 0) return Array.Empty<PlacementRow>();

        var playerByUser = cohort.ToDictionary(kv => kv.Value, kv => kv.Key);

        var byChart = new Dictionary<Guid, List<(int PlayerId, decimal Score)>>();
        foreach (var chunk in cohort.Values.Distinct().Chunk(UserChunk))
        foreach (var (userId, record) in await _scores.GetVerifiedBests(mix, chunk, ct))
        {
            if (record.Score is not { } score) continue;
            if (!chartBoards.ContainsKey(record.ChartId)) continue;
            if (!playerByUser.TryGetValue(userId, out var playerId)) continue;

            if (!byChart.TryGetValue(record.ChartId, out var rows))
                byChart[record.ChartId] = rows = new List<(int, decimal)>();
            rows.Add((playerId, score));
        }

        var boardIds = byChart.Keys.Select(c => chartBoards[c].Id).ToArray();
        var official = (await _snapshots.GetBoardPlacements(snapshotId, boardIds, PlacementScope.OfficialOnly, ct))
            .ToLookup(p => p.LeaderboardId);

        var results = new List<PlacementRow>();
        var shortBoards = 0;
        foreach (var (chartId, ledger) in byChart)
        {
            var board = chartBoards[chartId];
            var officialRows = official[board.Id].ToArray();
            var stored = SupplementMerge.RowsToStore(board.Id, officialRows, ledger);
            results.AddRange(stored);

            if (SupplementMerge.RowsAboveOfficialTail(
                    SupplementMerge.MergedBoard(officialRows.Concat(stored))) > 0) shortBoards++;
        }

        if (shortBoards > 0)
            _logger.LogInformation(
                "{Mix} snapshot {SnapshotId}: {Count} chart boards had supplemented rows above the official tail",
                mix, snapshotId, shortBoards);

        return results;
    }

    private async Task<IReadOnlyList<PlacementRow>> RatingBoardRows(int snapshotId, MixEnum mix,
        IReadOnlyList<BoardDimension> boards, IReadOnlyDictionary<int, Guid> cohort, CancellationToken ct)
    {
        var stats = new Dictionary<Guid, PlayerRatings>();
        foreach (var chunk in cohort.Values.Distinct().Chunk(UserChunk))
        foreach (var s in await _playerStats.GetStats(mix, chunk, ct))
            stats[s.UserId] = new PlayerRatings(s.SkillRating, s.SinglesRating, s.DoublesRating);

        var results = new List<PlacementRow>();
        foreach (var (name, pick) in RatingBoardValues)
        {
            var board = boards.FirstOrDefault(b =>
                b.LeaderboardType == LeaderboardTypes.Rating && b.Name == name);
            if (board == null) continue;

            var ledger = cohort
                .Select(kv => (PlayerId: kv.Key, Score: (decimal)(stats.TryGetValue(kv.Value, out var s)
                    ? pick(s)
                    : 0)))
                .Where(r => r.Score > 0)
                .ToArray();
            if (ledger.Length == 0) continue;

            var official = await _snapshots.GetBoardPlacements(snapshotId, board.Id, PlacementScope.OfficialOnly, ct);
            results.AddRange(SupplementMerge.RowsToStore(board.Id, official, ledger));
        }

        return results;
    }

    private static readonly (string Name, Func<PlayerRatings, double> Pick)[] RatingBoardValues =
    {
        (PumbilityBoards.Combined, r => r.Skill),
        (PumbilityBoards.Singles, r => r.Singles),
        (PumbilityBoards.Doubles, r => r.Doubles)
    };

    private readonly record struct PlayerRatings(double Skill, double Singles, double Doubles);

    private void EvictSnapshotCaches(MixEnum mix, int snapshotId)
    {
        foreach (var supplemented in OfficialCacheKeys.Readings)
            _cache.Remove(OfficialCacheKeys.SnapshotStats(mix, snapshotId, supplemented));
        foreach (var type in OfficialCacheKeys.WhatItTakesTypes)
            _cache.Remove(OfficialCacheKeys.WhatItTakes(mix, type, snapshotId));
    }
}
