using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class LeaderboardHubSaga :
    IRequestHandler<GetWeeklyHighlightsQuery, WeeklyHighlightsRecord?>,
    IRequestHandler<GetOfficialRankingsQuery, OfficialRankingsRecord>,
    IRequestHandler<GetOfficialPlayerProfileQuery, OfficialPlayerProfileRecord?>,
    IRequestHandler<GetOfficialPlayerStandingQuery, OfficialPlayerStandingRecord?>,
    IRequestHandler<GetOfficialPlayerNamesQuery, IReadOnlyList<string>>,
    IRequestHandler<SearchOfficialBoardTagsQuery, IReadOnlyList<OfficialPlayerRecord>>,
    IRequestHandler<ResolveOfficialPlayerQuery, OfficialPlayerResolution?>,
    IRequestHandler<ResolveOfficialPlayersQuery, IReadOnlyList<OfficialPlayerResolution>>,
    IRequestHandler<GetOfficialScoresForTagsQuery, OfficialTagScores>,
    IRequestHandler<GetOfficialPopularityQuery, IReadOnlyList<OfficialPopularityRecord>>,
    IRequestHandler<GetImportRunsQuery, IReadOnlyList<ImportRunRecord>>,
    IRequestHandler<GetWhatItTakesQuery, WhatItTakesRecord>,
    IRequestHandler<GetOfficialChartBoardQuery, OfficialChartBoardRecord?>,
    IRequestHandler<GetLinkedOfficialPlayerTagQuery, string?>,
    IRequestHandler<GetLinkedOfficialPlayerTagsQuery, IReadOnlyDictionary<Guid, string>>,
    IRequestHandler<GetOfficialChartPlacementsQuery, IReadOnlyDictionary<Guid, OfficialPlacementEstimate>>,
    IRequestHandler<GetOfficialPumbilityBoardQuery, OfficialPumbilityBoard?>,
    IRequestHandler<GetSupplementedSummaryQuery, SupplementedSummaryRecord>
{
    private const string PumbilityAll = PumbilityBoards.Combined;
    private const string PumbilitySingles = PumbilityBoards.Singles;
    private const string PumbilityDoubles = PumbilityBoards.Doubles;
    private const string CoOpType = "CoOp";

    private const string CoOpBoardName = "CO-OP (computed)";

    private const int PoolSize = 50;

    private static readonly object SnapshotStatsGate = new();

    private readonly IOfficialSnapshotRepository _snapshots;
    private readonly IOfficialRecordRepository _records;
    private readonly IMemoryCache _cache;
    private readonly IDateTimeOffsetAccessor _dateTime;

    public LeaderboardHubSaga(IOfficialSnapshotRepository snapshots, IOfficialRecordRepository records,
        IMemoryCache cache, IDateTimeOffsetAccessor dateTime)
    {
        _snapshots = snapshots;
        _records = records;
        _cache = cache;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyDictionary<Guid, OfficialPlacementEstimate>> Handle(
        GetOfficialChartPlacementsQuery request, CancellationToken cancellationToken)
    {
        var empty = (IReadOnlyDictionary<Guid, OfficialPlacementEstimate>)new Dictionary<Guid, OfficialPlacementEstimate>();
        if (request.Scores.Count == 0) return empty;

        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return empty;

        var wanted = request.Scores.GroupBy(s => s.ChartId).ToDictionary(g => g.Key, g => g.First().Score);
        var boards = (await _snapshots.GetBoards(request.Mix, cancellationToken))
            .Where(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartId != null
                                                                    && wanted.ContainsKey(b.ChartId.Value))
            .ToArray();
        if (boards.Length == 0) return empty;

        var me = await _snapshots.GetPlayerByUserId(request.Mix, request.UserId, cancellationToken);
        var placements = (await _snapshots.GetBoardPlacements(latest.Id, boards.Select(b => b.Id).ToArray(),
                PlacementScope.OfficialOnly, cancellationToken))
            .ToLookup(p => p.LeaderboardId);

        var results = new Dictionary<Guid, OfficialPlacementEstimate>();
        foreach (var board in boards)
        {
            var chartId = board.ChartId!.Value;
            var rows = placements[board.Id].ToArray();
            if (rows.Length == 0) continue;

            var score = wanted[chartId];
            var contenders = me == null ? rows : rows.Where(r => r.PlayerId != me.Id).ToArray();
            var place = contenders.Count(r => r.Score > score) + 1;
            if (place > rows.Length) continue;
            results[chartId] = new OfficialPlacementEstimate(place, rows.Length, latest.CompletedAt.Value);
        }

        return results;
    }

    public async Task<SupplementedSummaryRecord> Handle(GetSupplementedSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return new SupplementedSummaryRecord(0, 0, null);

        var (players, rows) = await _snapshots.CountSupplemented(latest.Id, cancellationToken);
        return new SupplementedSummaryRecord(players, rows, latest.CompletedAt);
    }

    public async Task<OfficialPumbilityBoard?> Handle(GetOfficialPumbilityBoardQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;

        var board = (await _snapshots.GetBoards(request.Mix, cancellationToken))
            .FirstOrDefault(b => b.LeaderboardType == LeaderboardTypes.Rating && b.Name == request.BoardName);
        if (board == null) return null;

        var values = (await _snapshots.GetBoardPlacements(latest.Id, board.Id, PlacementScope.OfficialOnly,
                cancellationToken))
            .Select(p => p.Score)
            .OrderByDescending(v => v)
            .ToArray();
        return values.Length == 0
            ? null
            : new OfficialPumbilityBoard(request.BoardName, latest.CompletedAt.Value, values);
    }

    public async Task<WeeklyHighlightsRecord?> Handle(GetWeeklyHighlightsQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;

        var previous = await _snapshots.GetSealedBefore(request.Mix, latest.Id, cancellationToken);
        var highlights = await _records.GetHighlights(latest.Id, request.Supplemented, cancellationToken);
        var players = (await _snapshots.GetPlayersByIds(
                highlights.SelectMany(h => new[] { h.PlayerId, h.DethronedPlayerId })
                    .Where(id => id != null).Select(id => id!.Value)
                    .Distinct().ToArray(), cancellationToken))
            .ToDictionary(p => p.Id);

        OfficialPlayerRecord? Resolve(int? playerId)
        {
            return playerId != null && players.TryGetValue(playerId.Value, out var player)
                ? ToRecord(player)
                : null;
        }

        var movers = highlights.Where(h => h.Kind == HighlightKinds.PumbilityMover)
            .OrderBy(h => h.SortOrder)
            .Select(h => new OfficialMoverRecord(Resolve(h.PlayerId)!, (int)h.PrevValue!, (int)h.NewValue!,
                h.Score ?? 0))
            .ToArray();
        var climbed = highlights.Where(h => h.Kind == HighlightKinds.BoardsClimbed)
            .OrderBy(h => h.SortOrder)
            .Select(h => new OfficialBoardsClimbedRecord(Resolve(h.PlayerId)!, (int)h.NewValue!,
                (int)h.PrevValue!, h.Level))
            .ToArray();
        var firsts = highlights
            .Where(h => h.Kind is HighlightKinds.FolderGradeFirst or HighlightKinds.ChartGradeFirst)
            .OrderByDescending(h => h.Kind == HighlightKinds.FolderGradeFirst).ThenBy(h => h.SortOrder)
            .Select(h => new OfficialGradeFirstRecord(Resolve(h.PlayerId)!, h.ChartId, h.ChartType, h.Level,
                h.GradeBand!, (int)h.Score!, h.Kind == HighlightKinds.FolderGradeFirst))
            .ToArray();
        var numberOnes = highlights.Where(h => h.Kind == HighlightKinds.NewNumberOne)
            .OrderBy(h => h.SortOrder)
            .Where(h => h.ChartId != null)
            .Select(h => new OfficialNewNumberOneRecord(Resolve(h.PlayerId)!, h.ChartId!.Value, (int)h.Score!,
                Resolve(h.DethronedPlayerId)))
            .ToArray();

        var pulseRow = highlights.FirstOrDefault(h => h.Kind == HighlightKinds.WeeklyPulse);
        var pulse = pulseRow == null
            ? null
            : new WeeklyPulseRecord((int)(pulseRow.PrevValue ?? 0), (int)(pulseRow.NewValue ?? 0),
                (int)(pulseRow.Score ?? 0), pulseRow.Level ?? 0);
        var gainers = highlights.Where(h => h.Kind == HighlightKinds.PumbilityGainer)
            .OrderBy(h => h.SortOrder)
            .Select(h => new OfficialGainerRecord(Resolve(h.PlayerId)!, h.PrevValue ?? 0, h.Score ?? 0,
                h.Level ?? 0, (int)(h.NewValue ?? 0)))
            .ToArray();
        var debuts = highlights.Where(h => h.Kind == HighlightKinds.Debut)
            .OrderBy(h => h.SortOrder)
            .Select(h => new OfficialDebutRecord(Resolve(h.PlayerId)!, (int)(h.Score ?? 0)))
            .ToArray();
        var floors = highlights.Where(h => h.Kind == HighlightKinds.FloorMark)
            .OrderBy(h => h.SortOrder)
            .Select(h => new OfficialFloorMarkRecord(h.SortOrder, h.Score ?? 0, h.PrevValue,
                h.Level, (int?)h.NewValue))
            .ToArray();

        return new WeeklyHighlightsRecord(latest.CompletedAt.Value, previous?.CompletedAt, movers, climbed,
            firsts, numberOnes, pulse, gainers, debuts, floors);
    }

    public async Task<OfficialRankingsRecord> Handle(GetOfficialRankingsQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null)
            return new OfficialRankingsRecord(null, false, Array.Empty<OfficialRankingRecord>());

        var stats = await GetSnapshotStats(request.Mix, latest.Id, request.Supplemented, cancellationToken);
        var boardName = request.Type switch
        {
            "Singles" => PumbilitySingles,
            "Doubles" => PumbilityDoubles,
            CoOpType => CoOpBoardName,
            _ => PumbilityAll
        };
        var pumbilityBoard = stats.RatingBoards.TryGetValue(boardName, out var board) ? board : null;

        if (pumbilityBoard == null && request.Type != CoOpType)
            return new OfficialRankingsRecord(latest.CompletedAt, true, Array.Empty<OfficialRankingRecord>());

        var previous = await _snapshots.GetSealedBefore(request.Mix, latest.Id, cancellationToken);
        IReadOnlyList<OfficialRankingRecord> rankings;
        if (pumbilityBoard != null)
        {
            IReadOnlyList<PlacementRow>? previousBoard = null;
            if (previous != null)
                previousBoard =
                    (await GetSnapshotStats(request.Mix, previous.Id, request.Supplemented, cancellationToken))
                    .RatingBoards.TryGetValue(boardName, out var prevBoard)
                        ? prevBoard
                        : null;
            var previousPlaces = previousBoard?.ToDictionary(p => p.PlayerId, p => p.Place)
                                 ?? new Dictionary<int, int>();
            rankings = pumbilityBoard
                .OrderBy(p => p.Place)
                .Select(p => BuildRanking(p.Place, EarlierPlace(previousPlaces, p.PlayerId, p.Place),
                    p.PlayerId, p.Score, stats, request.Type, p.IsSupplemented))
                .ToArray();
        }
        else
        {
            var previousRanks = previous == null
                ? new Dictionary<int, int>()
                : ComputedRanks(await GetSnapshotStats(request.Mix, previous.Id, request.Supplemented, cancellationToken),
                    request.Type);
            var currentRanks = ComputedRanks(stats, request.Type);
            rankings = currentRanks
                .OrderBy(kv => kv.Value)
                .Select(kv => BuildRanking(kv.Value, EarlierPlace(previousRanks, kv.Key, kv.Value),
                    kv.Key, stats.ByPlayer[kv.Key].RatingFor(request.Type), stats, request.Type,
                    stats.ByPlayer[kv.Key].IsSupplementedFor(request.Type)))
                .ToArray();
        }

        var players = (await _snapshots.GetPlayersByIds(rankings.Select(r => r.Player.PlayerId).ToArray(),
                cancellationToken))
            .ToDictionary(p => p.Id);
        return new OfficialRankingsRecord(latest.CompletedAt, pumbilityBoard != null, rankings
            .Select(r => players.TryGetValue(r.Player.PlayerId, out var player)
                ? r with { Player = ToRecord(player, r.Player.IsSupplemented) }
                : r)
            .ToArray());
    }

    private static OfficialRankingRecord BuildRanking(int rank, int? previousRank, int playerId, decimal rating,
        SnapshotStats stats, string type, bool isSupplemented)
    {
        var playerStats = stats.ByPlayer.TryGetValue(playerId, out var s) ? s : null;
        return new OfficialRankingRecord(rank, previousRank,
            new OfficialPlayerRecord(playerId, string.Empty, null, null, isSupplemented), rating,
            playerStats?.BoardsFor(type) ?? 0, playerStats?.PlayerType);
    }

    private static int? EarlierPlace(IReadOnlyDictionary<int, int> previousPlaces, int playerId, int place)
    {
        return previousPlaces.TryGetValue(playerId, out var was) ? was : EnteredFrom(previousPlaces.Count, place);
    }

    private static int? EnteredFrom(int previousRows, int place)
    {
        return place <= previousRows ? previousRows + 1 : null;
    }

    private static Dictionary<int, int> ComputedRanks(SnapshotStats stats, string type)
    {
        var ranked = stats.ByPlayer.Values
            .Where(p => p.RatingFor(type) > 0)
            .OrderByDescending(p => p.RatingFor(type))
            .ToArray();
        var ranks = new Dictionary<int, int>(ranked.Length);
        for (var i = 0; i < ranked.Length; i++) ranks[ranked[i].PlayerId] = i + 1;
        return ranks;
    }

    public async Task<OfficialPlayerStandingRecord?> Handle(GetOfficialPlayerStandingQuery request,
        CancellationToken cancellationToken)
    {
        var player = await _snapshots.GetPlayerByUserId(request.Mix, request.UserId, cancellationToken);
        if (player == null) return null;
        var profile = await Handle(new GetOfficialPlayerProfileQuery(request.Mix, player.Username),
            cancellationToken);
        if (profile == null) return null;

        async Task<int?> RankOn(string type)
        {
            var rankings = await Handle(new GetOfficialRankingsQuery(request.Mix, type), cancellationToken);
            return rankings.Rankings.FirstOrDefault(r => r.Player.PlayerId == player.Id)?.Rank;
        }

        var bestPlace = profile.Placements.Any(p => p.Place != null) ? profile.BestPlace : (int?)null;
        return new OfficialPlayerStandingRecord(player.Username, profile.PumbilityRank, profile.BoardsInTop,
            profile.NumberOnes, bestPlace,
            await RankOn("Singles"), await RankOn("Doubles"), await RankOn(CoOpType));
    }

    public async Task<OfficialPlayerProfileRecord?> Handle(GetOfficialPlayerProfileQuery request,
        CancellationToken cancellationToken)
    {
        var player = await _snapshots.GetPlayerByUsername(request.Mix, request.Username, cancellationToken);
        if (player == null) return null;

        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;

        var stats = await GetSnapshotStats(request.Mix, latest.Id, request.Supplemented, cancellationToken);
        var playerStats = stats.ByPlayer.TryGetValue(player.Id, out var s) ? s : null;

        var timeline = await _snapshots.GetPlayerTimeline(player.Id,
            request.Supplemented ? PlacementScope.IncludingSupplemented : PlacementScope.OfficialOnly,
            cancellationToken);
        var history = timeline.GroupBy(r => (r.SnapshotId, r.CompletedAt))
            .OrderBy(g => g.Key.CompletedAt)
            .Select(g =>
            {
                var pumbility = g.FirstOrDefault(r =>
                    r.LeaderboardType == LeaderboardTypes.Rating && r.BoardName == PumbilityAll);
                return new OfficialPlayerHistoryPoint(g.Key.CompletedAt, pumbility?.Score,
                    pumbility?.Place, g.Count(r => r.LeaderboardType == LeaderboardTypes.Chart));
            })
            .ToArray();

        var currentRows = timeline.Where(r => r.SnapshotId == latest.Id).ToArray();
        var pumbilityRow = currentRows.FirstOrDefault(r =>
            r.LeaderboardType == LeaderboardTypes.Rating && r.BoardName == PumbilityAll);
        var previous = await _snapshots.GetSealedBefore(request.Mix, latest.Id, cancellationToken);
        var previousPlaces = new Dictionary<Guid, int>();
        var previousPumbilityRank = (int?)null;
        if (previous != null)
        {
            var previousRows = timeline.Where(r => r.SnapshotId == previous.Id).ToArray();
            previousPlaces = previousRows
                .Where(r => r.LeaderboardType == LeaderboardTypes.Chart && r.ChartId != null)
                .GroupBy(r => r.ChartId!.Value)
                .ToDictionary(g => g.Key, g => g.First().Place);
            previousPumbilityRank = previousRows.FirstOrDefault(r =>
                r.LeaderboardType == LeaderboardTypes.Rating && r.BoardName == PumbilityAll)?.Place;
            if (previousPumbilityRank == null && pumbilityRow != null)
                previousPumbilityRank = EnteredFrom(await RowsOn(request.Mix, previous.Id, PumbilityAll,
                    request.Supplemented, cancellationToken), pumbilityRow.Place);
        }

        var chartRows = currentRows.Where(r =>
                r.LeaderboardType == LeaderboardTypes.Chart && r.ChartId != null)
            .ToArray();
        var placements = chartRows
            .OrderBy(r => r.Place).ThenByDescending(r => r.Score)
            .Select(r => new OfficialPlayerChartRecord(r.ChartId!.Value, r.Place,
                previousPlaces.TryGetValue(r.ChartId.Value, out var prev) ? prev - r.Place : null,
                (int)r.Score, playerStats?.ChartRatings.TryGetValue(r.ChartId.Value, out var rating) == true
                    ? rating
                    : 0, r.IsSupplemented))
            .ToArray();

        return new OfficialPlayerProfileRecord(
            ToRecord(player, chartRows.Length > 0 && chartRows.All(r => r.IsSupplemented)),
            playerStats?.PlayerType,
            pumbilityRow?.Score, pumbilityRow?.Place,
            pumbilityRow?.Place != null && previousPumbilityRank != null
                ? previousPumbilityRank - pumbilityRow.Place
                : null,
            chartRows.Length,
            chartRows.Count(r => r.Place == 1),
            chartRows.Length == 0 ? 0 : chartRows.Min(r => r.Place),
            chartRows.Count(r => r.Place <= 10),
            history, placements,
            pumbilityRow?.IsSupplemented ?? false,
            PoolsFor(stats, playerStats, currentRows));
    }

    private static IReadOnlyList<OfficialPlayerPoolRecord> PoolsFor(SnapshotStats stats,
        PlayerSnapshotStats? player, IReadOnlyList<PlayerTimelineRow> currentRows)
    {
        var pools = new List<OfficialPlayerPoolRecord> { Pool("All", PumbilityAll) };
        if (stats.RatingBoards.ContainsKey(PumbilitySingles)) pools.Add(Pool("Singles", PumbilitySingles));
        if (stats.RatingBoards.ContainsKey(PumbilityDoubles)) pools.Add(Pool("Doubles", PumbilityDoubles));
        return pools;

        OfficialPlayerPoolRecord Pool(string type, string boardName)
        {
            var published = currentRows.FirstOrDefault(r =>
                r.LeaderboardType == LeaderboardTypes.Rating && r.BoardName == boardName)?.Score;
            var rebuilt = (double)(player?.RatingFor(type) ?? 0m);
            var complete = published is { } value
                ? BoardPoolCheck.Confirms(rebuilt, (double)value)
                : (player?.ChartsInPool(type) ?? 0) >= PoolSize;
            return new OfficialPlayerPoolRecord(type, published, complete);
        }
    }

    public async Task<IReadOnlyList<string>> Handle(GetOfficialPlayerNamesQuery request,
        CancellationToken cancellationToken) =>
        await _snapshots.GetPlayerNames(request.Mix,
            request.Supplemented ? PlacementScope.IncludingSupplemented : PlacementScope.OfficialOnly,
            cancellationToken);

    public async Task<IReadOnlyList<OfficialPlayerRecord>> Handle(SearchOfficialBoardTagsQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Term)) return Array.Empty<OfficialPlayerRecord>();

        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        return latest == null
            ? Array.Empty<OfficialPlayerRecord>()
            : await _snapshots.SearchPlayersInSnapshot(latest.Id, request.Term, request.Take,
                cancellationToken);
    }

    public async Task<OfficialPlayerResolution?> Handle(ResolveOfficialPlayerQuery request,
        CancellationToken cancellationToken)
    {
        var resolved = await Handle(new ResolveOfficialPlayersQuery(request.Mix, new[] { request.Tag }),
            cancellationToken);
        return resolved.FirstOrDefault();
    }

    public async Task<IReadOnlyList<OfficialPlayerResolution>> Handle(ResolveOfficialPlayersQuery request,
        CancellationToken cancellationToken)
    {
        var players = await _snapshots.GetPlayersByUsernames(request.Mix, request.Tags, cancellationToken);
        if (players.Count == 0) return Array.Empty<OfficialPlayerResolution>();

        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        var current = latest == null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _snapshots.FilterNamesInSnapshot(latest.Id,
                players.Select(p => p.Username).ToArray(), cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return players
            .Select(p => new OfficialPlayerResolution(p.Username, p.UserId, p.Avatar,
                current.Contains(p.Username)))
            .ToArray();
    }

    public async Task<OfficialTagScores> Handle(GetOfficialScoresForTagsQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null || request.Tags.Count == 0 || request.ChartIds.Count == 0)
            return new OfficialTagScores(latest?.CompletedAt, Array.Empty<OfficialTagScore>());

        var players = await _snapshots.GetPlayersByUsernames(request.Mix, request.Tags, cancellationToken);
        if (players.Count == 0)
            return new OfficialTagScores(latest.CompletedAt, Array.Empty<OfficialTagScore>());

        var tagById = players.ToDictionary(p => p.Id, p => p.Username);
        var avatarById = players.ToDictionary(p => p.Id, p => p.Avatar);
        var placements = await _snapshots.GetChartPlacementsFor(latest.Id, tagById.Keys.ToArray(),
            request.ChartIds, PlacementScope.OfficialOnly, cancellationToken);

        return new OfficialTagScores(latest.CompletedAt, placements
            .Select(p => new OfficialTagScore(tagById[p.PlayerId], p.ChartId, p.Place, (int)p.Score,
                avatarById[p.PlayerId]))
            .ToArray());

    }

    public async Task<OfficialChartBoardRecord?> Handle(GetOfficialChartBoardQuery request,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null) return null;

        var board = (await _snapshots.GetBoards(request.Mix, cancellationToken))
            .FirstOrDefault(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartId == request.ChartId);
        if (board == null) return null;

        var stored = await _snapshots.GetBoardPlacements(latest.Id, board.Id,
            request.Supplemented ? PlacementScope.IncludingSupplemented : PlacementScope.OfficialOnly,
            cancellationToken);
        var placements = request.Supplemented ? SupplementMerge.MergedBoard(stored) : stored;
        var players = (await _snapshots.GetPlayersByIds(
                placements.Select(p => p.PlayerId).Distinct().ToArray(), cancellationToken))
            .ToDictionary(p => p.Id);
        return new OfficialChartBoardRecord(latest.CompletedAt.Value, placements
            .OrderBy(p => p.Place)
            .Select(p => new OfficialChartBoardEntryRecord(p.Place,
                players.TryGetValue(p.PlayerId, out var player)
                    ? ToRecord(player, p.IsSupplemented)
                    : new OfficialPlayerRecord(p.PlayerId, "?", null, null, p.IsSupplemented),
                (int)p.Score, p.IsSupplemented))
            .ToArray());
    }

    public async Task<string?> Handle(GetLinkedOfficialPlayerTagQuery request, CancellationToken cancellationToken)
    {
        return (await _snapshots.GetPlayerByUserId(request.Mix, request.UserId, cancellationToken))?.Username;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> Handle(GetLinkedOfficialPlayerTagsQuery request,
        CancellationToken cancellationToken)
    {
        return (await _snapshots.GetPlayersByUserIds(request.Mix, request.UserIds, cancellationToken))
            .Where(p => p.UserId != null)
            .GroupBy(p => p.UserId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.LastSeenAt).First().Username);
    }

    public async Task<IReadOnlyList<OfficialPopularityRecord>> Handle(GetOfficialPopularityQuery request,
        CancellationToken cancellationToken)
    {
        var history = await _snapshots.GetPopularityHistory(request.Mix, request.TrendSnapshots,
            cancellationToken);
        if (history.Count == 0) return Array.Empty<OfficialPopularityRecord>();

        var snapshotOrder = history.Select(h => h.SnapshotId).Distinct().ToArray();
        var current = history.Where(h => h.SnapshotId == snapshotOrder[0]).ToArray();
        var previous = snapshotOrder.Length > 1
            ? history.Where(h => h.SnapshotId == snapshotOrder[1])
                .ToDictionary(h => h.ChartId, h => h.Place)
            : new Dictionary<Guid, int>();
        var trend = history.GroupBy(h => h.ChartId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g
                .OrderByDescending(h => Array.IndexOf(snapshotOrder, h.SnapshotId))
                .Select(h => h.Place).ToArray());

        return current
            .OrderBy(c => c.Place)
            .Select(c => new OfficialPopularityRecord(c.ChartId, c.Place,
                previous.TryGetValue(c.ChartId, out var prev) ? prev : null,
                trend[c.ChartId]))
            .ToArray();
    }

    public async Task<IReadOnlyList<ImportRunRecord>> Handle(GetImportRunsQuery request,
        CancellationToken cancellationToken)
    {
        var next = SweepRuns.NextToFinish(await _snapshots.GetUnfinishedRuns(request.Mix, cancellationToken),
            await _snapshots.GetLatestSealed(request.Mix, cancellationToken), _dateTime.Now);
        return (await _snapshots.GetRecentRuns(request.Mix, request.Take, cancellationToken))
            .Select(r => new ImportRunRecord(r.Id, r.StartedAt, r.CompletedAt, r.IsBaseline, r.Stage,
                r.BoardsExpected, r.BoardsWritten, r.BoardsSkipped, r.Error, r.Id == next?.Id))
            .ToArray();
    }

    public async Task<WhatItTakesRecord> Handle(GetWhatItTakesQuery request, CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(request.Mix, cancellationToken);
        if (latest?.CompletedAt == null || MixProfiles.For(request.Mix).OfficialRankingDepth is not { } depth)
            return new WhatItTakesRecord(null, false, 0, null, Array.Empty<CutlineTierRecord>(),
                Array.Empty<BoardCutlineRecord>(), Array.Empty<CutlineHistoryPointRecord>());

        return (await _cache.GetOrCreateAsync(
            OfficialCacheKeys.WhatItTakes(request.Mix, request.Type, latest.Id), async entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromHours(12);
                return await BuildWhatItTakes(request.Mix, request.Type, depth, latest, cancellationToken);
            }))!;
    }

    private async Task<WhatItTakesRecord> BuildWhatItTakes(MixEnum mix, string type, int depth, SnapshotRun latest,
        CancellationToken ct)
    {
        var boardName = type switch
        {
            "Singles" => PumbilitySingles,
            "Doubles" => PumbilityDoubles,
            _ => PumbilityAll
        };
        var chartType = type == "Doubles" ? ChartType.Double : ChartType.Single;
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var stats = await GetSnapshotStats(mix, latest.Id, false, ct);
        var board = stats.RatingBoards.TryGetValue(boardName, out var rows)
            ? rows
            : Array.Empty<PlacementRow>();

        var previous = await _snapshots.GetSealedBefore(mix, latest.Id, ct);
        var previousBoard = previous == null
            ? Array.Empty<PlacementRow>()
            : (await GetSnapshotStats(mix, previous.Id, false, ct)).RatingBoards.TryGetValue(boardName, out var prev)
                ? prev
                : Array.Empty<PlacementRow>();

        CutlineTierRecord Tier(int rank, decimal value)
        {
            var previousValue = CutlineCalculator.ValueAtRank(previousBoard, rank);
            return new CutlineTierRecord(rank, value, value - previousValue,
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.AAA, value),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.S, value),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.SS, value),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.SSS, value));
        }

        var tiers = CutlineCalculator.TierLadder(depth)
            .Select(rank => (Rank: rank, Value: CutlineCalculator.ValueAtRank(board, rank)))
            .Where(t => t.Value != null)
            .Select(t => Tier(t.Rank, t.Value!.Value))
            .ToArray();
        var boardFull = board.Count >= depth;
        var entry = boardFull ? tiers.FirstOrDefault(t => t.Rank == depth) : null;

        var comparisons = new List<BoardCutlineRecord>();
        foreach (var (name, label) in new[]
                 {
                     (PumbilityAll, "All"), (PumbilitySingles, "Singles"), (PumbilityDoubles, "Doubles")
                 })
        {
            if (!stats.RatingBoards.TryGetValue(name, out var compareBoard)) continue;

            var compareFull = compareBoard.Count >= depth;
            var value = compareFull ? CutlineCalculator.ValueAtRank(compareBoard, depth) : null;
            var previousValue = CutlineCalculator.ValueAtRank(previous == null
                    ? Array.Empty<PlacementRow>()
                    : (await GetSnapshotStats(mix, previous.Id, false, ct)).RatingBoards.TryGetValue(name, out var pb)
                        ? pb
                        : Array.Empty<PlacementRow>(),
                depth);
            comparisons.Add(new BoardCutlineRecord(label, value, value - previousValue, compareFull));
        }

        var history = (await _snapshots.GetBoardFloorHistory(mix, boardName, depth, PlacementScope.OfficialOnly, ct))
            .Where(h => h.Count >= depth)
            .Select(h => new CutlineHistoryPointRecord(h.CompletedAt, h.MinScore,
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.AAA, h.MinScore),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.S, h.MinScore),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.SS, h.MinScore),
                CutlineCalculator.LevelFor(scoring, chartType, PhoenixLetterGrade.SSS, h.MinScore)))
            .ToArray();

        return new WhatItTakesRecord(latest.CompletedAt, boardFull, board.Count, entry, tiers, comparisons,
            history);
    }

    private static OfficialPlayerRecord ToRecord(PlayerDimension player, bool isSupplemented = false)
    {
        return new OfficialPlayerRecord(player.Id, player.Username, player.Avatar, player.UserId, isSupplemented);
    }

    private sealed record PlayerSnapshotStats(int PlayerId, int BoardsInTop, double RatingAll,
        double RatingSingles, double RatingDoubles, double RatingCoOp, int BoardsCoOp, RecapPlayerType? PlayerType,
        IReadOnlyDictionary<Guid, double> ChartRatings, bool IsSupplementedStandard, bool IsSupplementedCoOp,
        int BoardsSingles, int BoardsDoubles)
    {
        public bool IsSupplementedFor(string type)
        {
            return type == CoOpType ? IsSupplementedCoOp : IsSupplementedStandard;
        }

        public decimal RatingFor(string type)
        {
            return (decimal)(type switch
            {
                "Singles" => RatingSingles,
                "Doubles" => RatingDoubles,
                CoOpType => RatingCoOp,
                _ => RatingAll
            });
        }

        public int BoardsFor(string type)
        {
            return type == CoOpType ? BoardsCoOp : BoardsInTop;
        }

        public int ChartsInPool(string type)
        {
            return type switch
            {
                "Singles" => BoardsSingles,
                "Doubles" => BoardsDoubles,
                _ => BoardsSingles + BoardsDoubles
            };
        }
    }

    private sealed record SnapshotStats(
        IReadOnlyDictionary<int, PlayerSnapshotStats> ByPlayer,
        IReadOnlyDictionary<string, IReadOnlyList<PlacementRow>> RatingBoards);

    private async Task<int> RowsOn(MixEnum mix, int snapshotId, string boardName, bool supplemented,
        CancellationToken ct)
    {
        var stats = await GetSnapshotStats(mix, snapshotId, supplemented, ct);
        return stats.RatingBoards.TryGetValue(boardName, out var board) ? board.Count : 0;
    }

    private async Task<SnapshotStats> GetSnapshotStats(MixEnum mix, int snapshotId, bool supplemented,
        CancellationToken ct)
    {
        var key = OfficialCacheKeys.SnapshotStats(mix, snapshotId, supplemented);
        Task<SnapshotStats> shared;
        lock (SnapshotStatsGate)
        {
            shared = _cache.GetOrCreate(key, entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromHours(12);
                return Task.Run(() => BuildSnapshotStats(key, mix, snapshotId, supplemented));
            })!;
        }

        return await shared.WaitAsync(ct);
    }

    private async Task<SnapshotStats> BuildSnapshotStats(string key, MixEnum mix, int snapshotId, bool supplemented)
    {
        try
        {
            var details = await _snapshots.GetPlacementDetails(snapshotId,
                supplemented ? PlacementScope.IncludingSupplemented : PlacementScope.OfficialOnly,
                CancellationToken.None);
            return ComputeStats(mix, supplemented ? SupplementMerge.MergedBoards(details) : details);
        }
        catch
        {
            lock (SnapshotStatsGate) _cache.Remove(key);
            throw;
        }
    }

    private static SnapshotStats ComputeStats(MixEnum mix, IReadOnlyList<PlacementDetail> details)
    {
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var coopScoring = CoOpBoardCalculator.EstimateScoring(mix);
        var ratingBoards = details
            .Where(d => d.LeaderboardType == LeaderboardTypes.Rating)
            .GroupBy(d => d.BoardName)
            .ToDictionary(g => g.Key,
                g => (IReadOnlyList<PlacementRow>)g
                    .Select(d => new PlacementRow(d.LeaderboardId, d.PlayerId, d.Place, d.Score, d.IsSupplemented))
                    .OrderBy(p => p.Place).ToArray());

        var chartDetails = details.Where(d => d.LeaderboardType == LeaderboardTypes.Chart).ToArray();
        var standardByPlayer = chartDetails
            .Where(d => d.Level != null)
            .Select(d => (Detail: d, Type: BoardRowPricing.TypeOf(d.ChartType)))
            .Where(x => x.Type is { } type && type != ChartType.CoOp)
            .GroupBy(x => x.Detail.PlayerId)
            .ToDictionary(g => g.Key, g => g
                .Select(x => (x.Detail,
                    Rating: BoardRowPricing.Price(scoring, x.Type!.Value, x.Detail.Level!.Value,
                        (int)x.Detail.Score)))
                .ToArray());
        var coopByPlayer = chartDetails
            .Where(d => d.ChartType == ChartType.CoOp.ToString())
            .GroupBy(d => d.PlayerId)
            .ToDictionary(g => g.Key, g => g
                .Select(d => (Detail: d,
                    Rating: CoOpBoardCalculator.Rating(coopScoring, PhoenixScore.From((int)d.Score))))
                .ToArray());

        var byPlayer = new Dictionary<int, PlayerSnapshotStats>();
        foreach (var playerId in standardByPlayer.Keys.Union(coopByPlayer.Keys))
        {
            var contributions = standardByPlayer.TryGetValue(playerId, out var standard)
                ? standard
                : Array.Empty<(PlacementDetail Detail, double Rating)>();
            var coop = coopByPlayer.TryGetValue(playerId, out var c)
                ? c
                : Array.Empty<(PlacementDetail Detail, double Rating)>();
            var singlesPool = contributions.Where(x => x.Detail.ChartType == ChartType.Single.ToString()).ToArray();
            var doublesPool = contributions.Where(x => x.Detail.ChartType == ChartType.Double.ToString()).ToArray();
            var pool = singlesPool.Concat(doublesPool).ToArray();
            var top50 = pool.OrderByDescending(x => x.Rating).Take(50).ToArray();
            var singles = singlesPool.OrderByDescending(x => x.Rating).Take(50).Sum(x => x.Rating);
            var doubles = doublesPool.OrderByDescending(x => x.Rating).Take(50).Sum(x => x.Rating);
            var playerType = RecapPlayerTypeCalculator.Calculate(
                top50.Select(x => PhoenixScore.From((int)x.Detail.Score)).ToArray(), mix);
            byPlayer[playerId] = new PlayerSnapshotStats(playerId,
                contributions.Length,
                top50.Sum(x => x.Rating), singles, doubles,
                coop.Sum(x => x.Rating),
                coop.Length,
                playerType,
                contributions.Concat(coop).Where(x => x.Detail.ChartId != null)
                    .GroupBy(x => x.Detail.ChartId!.Value)
                    .ToDictionary(g => g.Key, g => g.Max(x => x.Rating)),
                pool.Length > 0 && pool.All(x => x.Detail.IsSupplemented),
                coop.Length > 0 && coop.All(x => x.Detail.IsSupplemented),
                singlesPool.Length, doublesPool.Length);
        }

        return new SnapshotStats(byPlayer, ratingBoards);
    }
}
