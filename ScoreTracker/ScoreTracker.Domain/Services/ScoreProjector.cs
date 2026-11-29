using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public sealed class ScoreProjector : IScoreProjector
{
    private readonly IPlayerHistoryRepository _history;
    private readonly IOfficialPlacementReader _official;
    private readonly IScoreReader _scores;
    private readonly IPlayerStatsReader _stats;

    public ScoreProjector(IScoreReader scores, IPlayerStatsReader stats, IPlayerHistoryRepository history,
        IOfficialPlacementReader official)
    {
        _scores = scores;
        _stats = stats;
        _history = history;
        _official = official;
    }

    public Task<ScoreProjection> Project(ScoreProjectionRequest request, CancellationToken cancellationToken)
    {
        if (request.Targets.Count == 0) return Task.FromResult(ScoreProjection.None());

        return request.Mix.UsesPhoenix2Pumbility()
            ? ProjectFromPumbilityPeers(request, cancellationToken)
            : ProjectFromCompetitiveBand(request, cancellationToken);
    }

    public async Task<double> CompetitiveLevel(MixEnum mix, ChartType chartType, Guid userId,
        CancellationToken cancellationToken)
    {
        return CompetitiveLevelFor(await _stats.GetStats(mix, userId, cancellationToken), chartType);
    }

    private async Task<ScoreProjection> ProjectFromCompetitiveBand(ScoreProjectionRequest request,
        CancellationToken cancellationToken)
    {
        var (mix, chartType, userId, targets, window, catalog, _, _, _, _) = request;
        var rungs = request.Rungs;

        var myLevel = await CompetitiveLevel(mix, chartType, userId, cancellationToken);
        if (myLevel <= 1) return ScoreProjection.None(myLevel);

        var peers = (await _stats.GetPlayersByCompetitiveRange(mix, chartType, myLevel, window, cancellationToken))
            .ToHashSet();
        peers.Remove(userId);
        var group = PeerGroup.Competitive(myLevel, window, peers.Count);
        if (peers.Count == 0) return ScoreProjection.None(myLevel, group);

        var wanted = targets.Select(t => t.ChartId).ToHashSet();
        var records = catalog == null
            ? (await _scores.GetPlayerScoresInLevelRange(mix, peers, chartType,
                targets.Min(t => t.Level), targets.Max(t => t.Level), cancellationToken)).ToArray()
            : (await _scores.GetPlayerScoresInLevelRange(mix, peers, chartType,
                PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, cancellationToken)).ToArray();
        var pools = catalog == null
            ? null
            : PumbilityPeerPools.Build(records, peers.Select(PeerVoice.Account).ToHashSet(), catalog,
                ScoringConfiguration.PumbilityScoring(mix, false));
        var peerScores = records.Where(s => wanted.Contains(s.ChartId)).ToArray();

        var voices = peerScores.Select(s => s.UserId).Distinct().ToArray();
        if (voices.Length == 0)
            return new ScoreProjection(new Dictionary<Guid, PhoenixScore>(), 0, myLevel, 0, group, pools,
                new Dictionary<Guid, PeerLadder>());

        var levelNow = (await _stats.GetStats(mix, voices, cancellationToken))
            .ToDictionary(s => s.UserId, s => CompetitiveLevelFor(s, chartType));
        var history = (await _history.GetHistory(mix, voices, cancellationToken))
            .GroupBy(h => h.UserId)
            .ToDictionary(g => g.Key, g => g.OrderBy(h => h.Date).ToArray());

        var projected = new Dictionary<Guid, PhoenixScore>();
        var ladders = new Dictionary<Guid, PeerLadder>();
        var contributors = new HashSet<Guid>();
        var freshnessSum = 0.0;
        var freshnessCount = 0;
        foreach (var chart in peerScores.GroupBy(s => s.ChartId))
        {
            var contributing = chart.Where(s => levelNow.ContainsKey(s.UserId)).ToArray();
            var scored = contributing
                .Select(s => new PeerScore((int)s.Score, levelNow[s.UserId],
                    LevelWhenSet(history, s.UserId, s.RecordedAt, chartType, levelNow[s.UserId])))
                .ToArray();

            var ladder = PeerEstimator.Ladder(scored, rungs);
            if (ladder == null) continue;

            for (var i = 0; i < scored.Length; i++)
            {
                contributors.Add(contributing[i].UserId);
                freshnessSum += PeerEstimator.GrowthWeight(scored[i].Growth);
            }

            freshnessCount += scored.Length;
            projected[chart.Key] = ladder.At(request.PrimaryQuantile);
            ladders[chart.Key] = ladder;
        }

        return new ScoreProjection(projected, contributors.Count, myLevel,
            freshnessCount == 0 ? 0 : freshnessSum / freshnessCount, group, pools, ladders);
    }

    private static double LevelWhenSet(IReadOnlyDictionary<Guid, PlayerRatingRecord[]> history, Guid userId,
        DateTimeOffset? recordedAt, ChartType chartType, double fallback)
    {
        if (recordedAt == null || !history.TryGetValue(userId, out var rows) || rows.Length == 0)
            return fallback;

        PlayerRatingRecord? preceding = null;
        foreach (var row in rows)
        {
            if (row.Date > recordedAt.Value) break;
            preceding = row;
        }

        var chosen = preceding ?? rows[0];
        var level = chartType == ChartType.Single ? chosen.SinglesLevel : chosen.DoublesLevel;
        return level > 1 ? level : fallback;
    }

    private async Task<ScoreProjection> ProjectFromPumbilityPeers(ScoreProjectionRequest request,
        CancellationToken cancellationToken)
    {
        var (mix, chartType, userId, targets, _, catalog, _, projectedTotal, totalIsEstimate, _) = request;

        var mine = await _stats.GetStats(mix, userId, cancellationToken);
        var myLevel = CompetitiveLevelFor(mine, chartType);

        var ownPool = PoolCount(await _scores.GetPlayerScoresInLevelRange(mix, new[] { userId }, chartType,
            PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, cancellationToken));

        var gate = projectedTotal is null ? PeerGroup.PumbilityPoolSize : PeerGroup.PumbilityProjectionGate;
        var center = projectedTotal ?? PoolOfType(mine, chartType);
        if (ownPool < gate)
            return ScoreProjection.None(myLevel, PeerGroup.Pumbility(center, 0, ownPool, gate, totalIsEstimate));

        var candidates = (await _stats.GetPlayersByPoolOfType(mix, chartType,
                center - PeerGroup.PumbilityWindowBelow, center + PeerGroup.PumbilityWindowAbove, cancellationToken))
            .ToHashSet();
        candidates.Remove(userId);

        var records = (await _scores.GetPlayerScoresInLevelRange(mix, candidates, chartType,
                PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, cancellationToken))
            .ToArray();
        var peers = records
            .GroupBy(s => s.UserId)
            .Where(g => PoolCount(g) >= PeerGroup.PumbilityPoolSize)
            .Select(g => g.Key)
            .ToHashSet();
        var board = await _official.GetBoardPeers(mix, chartType,
            center - PeerGroup.PumbilityWindowBelow, center + PeerGroup.PumbilityWindowAbove, userId,
            cancellationToken);
        var boardPeers = board?.Peers.Where(p => p.AccountId == null).ToArray()
                         ?? Array.Empty<BoardPeerReading>();
        var voiceOf = new Dictionary<int, PeerVoice>();
        var boardTotals = new Dictionary<PeerVoice, double>();
        foreach (var peer in boardPeers)
        {
            var voice = PeerVoice.FromBoard(peer.BoardPlayerIds[0], peer.Tag);
            boardTotals[voice] = peer.Pool;
            foreach (var id in peer.BoardPlayerIds) voiceOf[id] = voice;
        }

        var voices = peers.Select(PeerVoice.Account).Concat(boardTotals.Keys).ToHashSet();
        var group = PeerGroup.Pumbility(center, voices.Count, ownPool, gate, totalIsEstimate,
            boardTotals.Count, boardTotals.Count > 0 ? board?.AsOf : null);
        if (voices.Count == 0) return ScoreProjection.None(myLevel, group);

        var boardScores = boardPeers.Length == 0
            ? Array.Empty<BoardPeerScore>()
            : (await _official.GetBoardScores(mix, chartType, voiceOf.Keys.ToArray(),
                    PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, cancellationToken))
                .Where(r => voiceOf.ContainsKey(r.BoardPlayerId))
                .GroupBy(r => (voiceOf[r.BoardPlayerId], r.ChartId))
                .Select(g => new BoardPeerScore(g.Key.Item1, g.Key.ChartId, g.Max(r => r.Score)))
                .ToArray();

        var pools = catalog == null
            ? null
            : PumbilityPeerPools.Build(records, voices, catalog,
                ScoringConfiguration.PumbilityScoring(mix, false), boardScores, boardTotals);

        var wanted = targets.Select(t => t.ChartId).ToHashSet();
        var heard = records
            .Where(s => peers.Contains(s.UserId) && wanted.Contains(s.ChartId))
            .Select(s => (Voice: PeerVoice.Account(s.UserId), s.ChartId, Score: (int)s.Score))
            .Concat(boardScores.Where(b => wanted.Contains(b.ChartId))
                .Select(b => (b.Voice, b.ChartId, b.Score)))
            .GroupBy(s => s.ChartId)
            .ToArray();

        var (projected, ladders, contributors) = Estimate(heard, PeerEstimator.Phoenix2MinimumPeers, request);

        var relaxed = projected.Count == 0 && request.RelaxFloorWhenEmpty;
        if (relaxed) (projected, ladders, contributors) = Estimate(heard, 1, request);

        return new ScoreProjection(projected, contributors.Count, myLevel, 1.0,
            group with { AnsweredBelowFloor = relaxed && projected.Count > 0 }, pools, ladders);
    }

    private static (Dictionary<Guid, PhoenixScore> Projected, Dictionary<Guid, PeerLadder> Ladders,
        HashSet<PeerVoice> Contributors) Estimate(
            IEnumerable<IGrouping<Guid, (PeerVoice Voice, Guid ChartId, int Score)>> heard, int minimumPeers,
            ScoreProjectionRequest request)
    {
        var projected = new Dictionary<Guid, PhoenixScore>();
        var ladders = new Dictionary<Guid, PeerLadder>();
        var contributors = new HashSet<PeerVoice>();
        foreach (var chart in heard)
        {
            var voices = chart.ToArray();
            var scored = voices.Select(s => new PeerScore(s.Score, 0, 0)).ToArray();
            var ladder = PeerEstimator.Ladder(scored, request.Rungs, 0, minimumPeers);
            if (ladder == null) continue;

            foreach (var voice in voices) contributors.Add(voice.Voice);
            projected[chart.Key] = ladder.At(request.PrimaryQuantile);
            ladders[chart.Key] = ladder;
        }

        return (projected, ladders, contributors);
    }

    private static int PoolCount(IEnumerable<UserPhoenixScore> records)
    {
        return records.Select(s => s.ChartId).Distinct().Count();
    }

    private static double PoolOfType(PlayerStatsRecord stats, ChartType chartType)
    {
        return chartType.Category() switch
        {
            ChartTypeCategory.Single => stats.SinglesRating,
            ChartTypeCategory.Double => stats.DoublesRating,
            _ => stats.SkillRating
        };
    }

    private static double CompetitiveLevelFor(PlayerStatsRecord stats, ChartType chartType)
    {
        return chartType.Category() switch
        {
            ChartTypeCategory.Single => stats.SinglesCompetitiveLevel,
            ChartTypeCategory.Double => stats.DoublesCompetitiveLevel,
            _ => stats.CompetitiveLevel
        };
    }
}
