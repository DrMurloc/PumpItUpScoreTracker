using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed class PumbilityProjectionSaga : IRequestHandler<ProjectPumbilityGainsQuery, PumbilityProjection>,
        IRequestHandler<GetPumbilityPeersPageQuery, PumbilityPeersPageRecord>,
        IRequestHandler<GetPumbilityPeersQuery, IReadOnlyCollection<PeerVoice>>
    {
        private const double ScoringLevelWindow = 2.0;

        private const int MaxTargets = 100;

        internal const string PrevalenceListName = "Prevalence";

        private readonly PumbilityProjectionCache _cache;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IMediator _mediator;
        private readonly IOfficialPlacementReader _official;
        private readonly IScoreProjector _projector;
        private readonly IScoreReader _scores;
        private readonly IPlayerStatsReader _stats;
        private readonly IUserReader _users;

        public PumbilityProjectionSaga(IMediator mediator, IScoreProjector projector,
            PumbilityProjectionCache cache, IScoreReader scores, IPlayerStatsReader stats, IUserReader users,
            ICurrentUserAccessor currentUser, IOfficialPlacementReader official)
        {
            _mediator = mediator;
            _projector = projector;
            _cache = cache;
            _scores = scores;
            _stats = stats;
            _users = users;
            _currentUser = currentUser;
            _official = official;
        }

        public async Task<PumbilityProjection> Handle(ProjectPumbilityGainsQuery request,
            CancellationToken cancellationToken)
        {
            var sweep = await _cache.GetOrAdd(request.UserId, request.Mix,
                () => Estimate(request.UserId, request.Mix));
            return await Price(sweep, request, cancellationToken);
        }

        public async Task<PumbilityPeersPageRecord> Handle(GetPumbilityPeersPageQuery request,
            CancellationToken cancellationToken)
        {
            var (userId, mix, pool, energy) = request;
            var quantile = energy.Quantile();

            var sweep = await _cache.GetOrAdd(userId, mix, () => Estimate(userId, mix));
            var types = pool is { } only ? new[] { only } : PumbilityPools.TypesOn(mix).ToArray();
            var groups = types.Where(sweep.Peers.ContainsKey).ToDictionary(t => t, t => sweep.Peers[t]);
            var lit = types.Where(sweep.PeerPools.ContainsKey).ToArray();
            if (lit.Length == 0)
                return PumbilityPeersPageRecord.Empty(mix, pool) with { Peers = groups };

            var charts = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken)).ToDictionary(c => c.Id);
            var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
            var mine = (await _scores.GetBestScores(mix, userId, cancellationToken))
                .Where(r => r.Score != null && !r.IsBroken && charts.ContainsKey(r.ChartId))
                .ToDictionary(r => r.ChartId);

            var entries = new List<PeerPoolEntry>();
            var alone = new List<PeerAloneEntry>();
            var myPools = new Dictionary<ChartType, IReadOnlyDictionary<Guid, int>>();
            var unheld = new List<PeerPoolEntry>();
            var rarityLevels = new Dictionary<ChartType, IReadOnlyList<int>>();
            foreach (var type in lit)
            {
                var summary = sweep.PeerPools[type];
                var peerCount = summary.Peers.Count;

                var myPool = MyPoolOf(type, mine, charts, scoring);
                var myRank = myPool.Select((r, i) => (r.ChartId, Rank: i + 1)).ToDictionary(r => r.ChartId, r => r.Rank);
                myPools[type] = myRank;

                var held = summary.Charts.Where(kv => kv.Value.Holders > 0).ToDictionary(kv => kv.Key, kv => kv.Value.Points);
                var tiers = TierListProcessor.ProcessIntoLogScaledTierList(PrevalenceListName, held)
                    .ToDictionary(e => e.ChartId);

                foreach (var (chartId, chart) in summary.Charts)
                {
                    if (chart.Holders == 0) continue;
                    var tier = tiers[chartId];
                    var myScore = mine.TryGetValue(chartId, out var record) ? record.Score : null;
                    entries.Add(new PeerPoolEntry(chartId, type, chart.Holders, peerCount, chart.Points, tier.Category,
                        tier.Order, chart.Scored,
                        myRank.TryGetValue(chartId, out var rank) ? rank : null,
                        myScore, record?.Plate,
                        myScore is { } s ? chart.PercentileOf((int)s) : null,
                        chart.ProjectedAt(quantile)));
                }

                foreach (var (chartId, rating) in myPool)
                {
                    if (summary.Charts.TryGetValue(chartId, out var c) && c.Holders > 0) continue;
                    var record = mine[chartId];
                    alone.Add(new PeerAloneEntry(chartId, type, myRank[chartId], record.Score!.Value, record.Plate, rating));
                }

                var levels = PumbilityPeerPools.LevelsInReach(summary, charts);
                rarityLevels[type] = levels;
                var inReach = levels.ToHashSet();
                foreach (var candidate in charts.Values.Where(c => c.Type == type && inReach.Contains((int)c.Level)))
                {
                    var known = summary.Charts.GetValueOrDefault(candidate.Id);
                    if (known is { Holders: > 0 }) continue;
                    var myScore = mine.TryGetValue(candidate.Id, out var record) ? record.Score : null;
                    unheld.Add(new PeerPoolEntry(candidate.Id, type, 0, peerCount, 0, TierListCategory.Unrecorded, 0,
                        known?.Scored ?? 0,
                        myRank.TryGetValue(candidate.Id, out var rank) ? rank : null,
                        myScore, record?.Plate,
                        myScore is { } score && known != null ? known.PercentileOf((int)score) : null,
                        known?.ProjectedAt(quantile)));
                }
            }

            var (roster, privatePeers, you) = await Roster(mix, userId, lit, sweep, myPools, cancellationToken);
            var undercounted = await Undercounted(mix, lit, sweep, entries.Concat(unheld), charts, cancellationToken);
            return new PumbilityPeersPageRecord(mix, pool, groups, entries, alone, roster, privatePeers, you,
                unheld, rarityLevels, undercounted);
        }

        private async Task<IReadOnlySet<Guid>> Undercounted(MixEnum mix, IEnumerable<ChartType> lit,
            ProjectionSweep sweep, IEnumerable<PeerPoolEntry> listed, IReadOnlyDictionary<Guid, Chart> charts,
            CancellationToken cancellationToken)
        {
            var rebuilt = lit.Where(type => sweep.PeerPools[type].Peers.Any(peer => peer.IsFromBoard)).ToHashSet();
            if (rebuilt.Count == 0) return new HashSet<Guid>();

            var rankings = await _official.GetChartRankings(mix, cancellationToken);
            return listed.Where(entry => rebuilt.Contains(entry.ChartType))
                .Where(entry => rankings.TryGetValue(entry.ChartId, out var ranking) &&
                                charts.TryGetValue(entry.ChartId, out var chart) &&
                                CrowdedRanking.HidesHolders(chart, ranking))
                .Select(entry => entry.ChartId)
                .ToHashSet();
        }

        public async Task<IReadOnlyCollection<PeerVoice>> Handle(GetPumbilityPeersQuery request,
            CancellationToken cancellationToken)
        {
            if (!_currentUser.IsLoggedIn) return Array.Empty<PeerVoice>();
            var userId = _currentUser.User.Id;
            var sweep = await _cache.GetOrAdd(userId, request.Mix, () => Estimate(userId, request.Mix));
            return sweep.PeerPools.TryGetValue(request.ChartType, out var summary)
                ? summary.Peers.ToArray()
                : Array.Empty<PeerVoice>();
        }

        private static (Guid ChartId, double Rating)[] MyPoolOf(ChartType type,
            IReadOnlyDictionary<Guid, RecordedPhoenixScore> mine, IReadOnlyDictionary<Guid, Chart> charts,
            ScoringConfiguration scoring)
        {
            return mine.Values
                .Where(r => charts[r.ChartId].Type == type)
                .Select(r => (r.ChartId, Rating: scoring.GetScore(charts[r.ChartId], r.Score!.Value,
                    r.Plate ?? PhoenixPlate.RoughGame, r.IsBroken)))
                .Where(r => r.Rating > 0)
                .OrderByDescending(r => r.Rating).ThenBy(r => r.ChartId)
                .Take(PumbilityPeerPools.PoolSize)
                .ToArray();
        }

        private async Task<(IReadOnlyList<PeerRosterEntry> Roster, int PrivatePeers, PeerRosterEntry? You)> Roster(
            MixEnum mix, Guid userId, IReadOnlyCollection<ChartType> lit, ProjectionSweep sweep,
            IReadOnlyDictionary<ChartType, IReadOnlyDictionary<Guid, int>> myPools, CancellationToken cancellationToken)
        {
            var peerFor = new Dictionary<PeerVoice, HashSet<ChartType>>();
            foreach (var type in lit)
            foreach (var peer in sweep.PeerPools[type].Peers)
            {
                if (!peerFor.TryGetValue(peer, out var types)) peerFor[peer] = types = new HashSet<ChartType>();
                types.Add(type);
            }

            var me = PeerVoice.Account(userId);
            var ids = peerFor.Keys.Where(p => p.UserId != null).Select(p => p.UserId!.Value)
                .Append(userId).Distinct().ToArray();
            var users = (await _users.GetUsers(ids, cancellationToken)).ToDictionary(u => u.Id);
            var stats = (await _stats.GetStats(mix, ids, cancellationToken)).ToDictionary(s => s.UserId);

            IReadOnlyDictionary<ChartType, int> OverlapOf(PeerVoice voice, IReadOnlySet<ChartType>? types)
            {
                var overlap = new Dictionary<ChartType, int>();
                if (types == null) return overlap;
                foreach (var type in types)
                    overlap[type] = sweep.PeerPools[type].Pools.TryGetValue(voice, out var held)
                        ? held.Count(myPools[type].ContainsKey)
                        : 0;
                return overlap;
            }

            PeerRosterEntry Row(PeerVoice voice, User user)
            {
                var stat = stats.GetValueOrDefault(voice.UserId!.Value);
                var total = stat?.SkillRating ?? 0;
                peerFor.TryGetValue(voice, out var types);
                return new PeerRosterEntry(user, total,
                    mix.UsesPhoenix2Pumbility() ? Phoenix2PumbilityLevel.From(mix, total).Index : null,
                    stat?.SinglesCompetitiveLevel ?? 0, stat?.DoublesCompetitiveLevel ?? 0,
                    types ?? new HashSet<ChartType>(), OverlapOf(voice, types), null);
            }

            PeerRosterEntry BoardRow(PeerVoice voice)
            {
                peerFor.TryGetValue(voice, out var types);
                var total = lit.Select(type => sweep.PeerPools[type].TotalsFromBoard
                        .TryGetValue(voice, out var published) ? published : 0d)
                    .DefaultIfEmpty(0d).Max();
                return new PeerRosterEntry(null, total,
                    mix.UsesPhoenix2Pumbility() ? Phoenix2PumbilityLevel.From(mix, total).Index : null, 0, 0,
                    types ?? new HashSet<ChartType>(), OverlapOf(voice, types), voice.Tag);
            }

            var roster = peerFor.Keys
                .Where(p => p.IsFromBoard || (users.TryGetValue(p.UserId!.Value, out var u) && u.IsPublic))
                .Select(p => p.IsFromBoard ? BoardRow(p) : Row(p, users[p.UserId!.Value]))
                .OrderByDescending(r => r.Total)
                .ToArray();
            var privatePeers = peerFor.Keys.Count(p =>
                !p.IsFromBoard && (!users.TryGetValue(p.UserId!.Value, out var u) || !u.IsPublic));
            var you = users.TryGetValue(userId, out var mine) ? Row(me, mine) : null;
            return (roster, privatePeers, you);
        }

        private async Task<ProjectionSweep> Estimate(Guid userId, MixEnum mix)
        {
            var charts = (await _mediator.Send(new GetChartsQuery(mix), CancellationToken.None))
                .ToDictionary(c => c.Id);
            var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

            var singlesType = PumbilityPools.SinglesOn(mix);
            var doublesType = PumbilityPools.DoublesOn(mix);
            var singles = await BuildPool(singlesType, userId, mix, charts, scoring, CancellationToken.None);
            var doubles = await BuildPool(doublesType, userId, mix, charts, scoring, CancellationToken.None);
            var floor = Math.Min(singles.Baseline, doubles.Baseline);

            var finish = mix.UsesPhoenix2Pumbility()
                ? new Dictionary<ChartType, (double Total, bool IsEstimate)?>
                {
                    [singlesType] = FinishedTotal(singles), [doublesType] = FinishedTotal(doubles)
                }
                : new Dictionary<ChartType, (double Total, bool IsEstimate)?>();

            var scoringLevels = mix.UsesPhoenix2Pumbility()
                ? new Dictionary<Guid, double>()
                : await _mediator.Send(new GetChartScoringLevelsQuery(mix), CancellationToken.None);

            var ladders = new Dictionary<Guid, PeerLadder>();
            var peers = new Dictionary<ChartType, PeerGroup>();
            var pools = new Dictionary<ChartType, PeerPoolSummary>();
            var scope = new ProjectionScope(mix, charts, scoringLevels, scoring, floor, finish);

            foreach (var chartType in PumbilityPools.TypesOn(mix))
                await ProjectType(chartType, userId, scope, ladders, peers, pools, CancellationToken.None);

            return new ProjectionSweep(ladders, peers, pools);
        }

        private async Task<PumbilityProjection> Price(ProjectionSweep sweep,
            ProjectPumbilityGainsQuery request, CancellationToken cancellationToken)
        {
            var mix = request.Mix;
            var charts = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken))
                .ToDictionary(c => c.Id);
            var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

            var pool = await BuildPool(request.ChartType, request.UserId, mix, charts, scoring, cancellationToken);

            var quantile = request.Energy.Quantile();
            var expectedScore = request.ChartType is { } only
                ? sweep.Ladders.Where(kv => charts.TryGetValue(kv.Key, out var c) && c.Type == only)
                    .ToDictionary(kv => kv.Key, kv => kv.Value.At(quantile))
                : sweep.Ladders.Where(kv => charts.ContainsKey(kv.Key))
                    .ToDictionary(kv => kv.Key, kv => kv.Value.At(quantile));

            var chartDifficulty = (await _mediator.Send(new GetTierListQuery("Pass Count", mix), cancellationToken))
                .ToDictionary(s => s.ChartId, e => e.Category);
            var mine = (await _scores.GetBestScores(mix, request.UserId, cancellationToken))
                .Where(s => s.Score != null)
                .ToDictionary(s => s.ChartId);

            var projectedGains = new Dictionary<Guid, double>();
            foreach (var kv in expectedScore)
            {
                var chart = charts[kv.Key];
                var held = mine.GetValueOrDefault(kv.Key);
                var expectedPumbility = ProjectedBest.Value(scoring, chart, kv.Value,
                    ProjectedBest.PeerPlate(kv.Value, held), held);

                var floor = pool.Ratings.TryGetValue(kv.Key, out var current)
                    ? Math.Max(current, pool.Baseline)
                    : pool.Baseline;
                var gain = expectedPumbility - floor;
                if (gain <= 0) continue;
                projectedGains[kv.Key] = gain;
            }

            var ranked = projectedGains
                .OrderByDescending(kv => kv.Value)
                .Take(MaxTargets)
                .ToDictionary(kv => kv.Key, kv => kv.Value);

            return new PumbilityProjection(
                expectedScore.Where(kv => ranked.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value),
                ranked,
                chartDifficulty,
                sweep.Peers);
        }

        private static (double Total, bool IsEstimate)? FinishedTotal(PoolState pool)
        {
            var ranked = pool.Ratings.Values.OrderByDescending(v => v).ToArray();
            if (ranked.Length >= PumbilityPeerPools.PoolSize)
                return (ranked.Take(PumbilityPeerPools.PoolSize).Sum(), false);
            if (ranked.Length == 0) return null;
            return (ranked.Sum() + (PumbilityPeerPools.PoolSize - ranked.Length) * ranked[^1], true);
        }

        private sealed record ProjectionScope(MixEnum Mix, IReadOnlyDictionary<Guid, Chart> Charts,
            IDictionary<Guid, double> ScoringLevels, ScoringConfiguration Scoring, double Baseline,
            IReadOnlyDictionary<ChartType, (double Total, bool IsEstimate)?> Finish);

        private async Task ProjectType(ChartType chartType, Guid userId, ProjectionScope scope,
            IDictionary<Guid, PeerLadder> into,
            IDictionary<ChartType, PeerGroup> peers, IDictionary<ChartType, PeerPoolSummary> pools,
            CancellationToken cancellationToken)
        {
            var (mix, charts, scoringLevels, scoring, baseline, finishByType) = scope;
            var finish = finishByType.GetValueOrDefault(chartType);

            var candidates = charts.Values.Where(c => c.Type == chartType);
            if (!mix.UsesPhoenix2Pumbility())
            {
                var myLevel = await _projector.CompetitiveLevel(mix, chartType, userId, cancellationToken);
                if (myLevel <= 1) return;
                candidates = candidates
                    .Where(c => Math.Abs(ScoringLevelOf(c, scoringLevels) - myLevel) <= ScoringLevelWindow);
            }

            var scoped = candidates
                .Where(c => scoring.GetScore(c, PhoenixScore.Max, PhoenixPlate.PerfectGame, false) > baseline)
                .Select(c => new ProjectionTarget(c.Id, (int)c.Level))
                .ToArray();
            if (scoped.Length == 0) return;

            var projected = await _projector.Project(
                new ScoreProjectionRequest(mix, chartType, userId, scoped, PeerEstimator.CompetitiveWindow, charts,
                    RelaxFloorWhenEmpty: true, ProjectedTotal: finish?.Total,
                    ProjectedTotalIsEstimate: finish?.IsEstimate ?? false, Quantiles: EnergyRungs.All),
                cancellationToken);

            if (projected.Ladders != null)
                foreach (var (chartId, ladder) in projected.Ladders) into[chartId] = ladder;
            if (projected.Group is { } group) peers[chartType] = group;
            if (projected.PeerPools is { } summary) pools[chartType] = summary;
        }

        private static double ScoringLevelOf(Chart chart, IDictionary<Guid, double> scoringLevels)
        {
            return scoringLevels.TryGetValue(chart.Id, out var level) ? level : (int)chart.Level;
        }

        private async Task<PoolState> BuildPool(ChartType? chartType, Guid userId, MixEnum mix,
            IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
            CancellationToken cancellationToken)
        {
            var topScores = (await _mediator.Send(
                    new GetTop50ForPlayerQuery(userId, chartType, 100, mix), cancellationToken))
                .ToDictionary(s => s.ChartId);
            var ratings = topScores.ToDictionary(kv => kv.Key,
                kv => scoring.GetScore(charts[kv.Key], kv.Value.Score!.Value,
                    kv.Value.Plate ?? PhoenixPlate.RoughGame, kv.Value.IsBroken));
            var top50 = ratings.OrderByDescending(kv => kv.Value).Take(50).ToArray();
            var baseline = ratings.Count >= 50 ? top50.Min(kv => kv.Value) : 0;
            return new PoolState(ratings, baseline);
        }

        private sealed record PoolState(IReadOnlyDictionary<Guid, double> Ratings, double Baseline);
    }
}
