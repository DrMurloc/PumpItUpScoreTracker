using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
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
    internal sealed class PumbilityCohortSaga : IRequestHandler<GetPumbilityTitleCohortQuery, PumbilityCohortRecord>
    {
        private readonly PumbilityCohortCache _cache;
        private readonly IMediator _mediator;
        private readonly IOfficialPlacementReader _official;
        private readonly IScoreReader _scores;
        private readonly IPlayerStatsReader _stats;
        private readonly ITitleRepository _titles;

        public PumbilityCohortSaga(IMediator mediator, PumbilityCohortCache cache, IScoreReader scores,
            IPlayerStatsReader stats, ITitleRepository titles, IOfficialPlacementReader official)
        {
            _mediator = mediator;
            _cache = cache;
            _scores = scores;
            _stats = stats;
            _titles = titles;
            _official = official;
        }

        public async Task<PumbilityCohortRecord> Handle(GetPumbilityTitleCohortQuery request,
            CancellationToken cancellationToken)
        {
            var (userId, mix, pool, chosen) = request;
            var charts = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken)).ToDictionary(c => c.Id);
            var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

            var (band, reading) = await Cohort(mix, pool, userId, chosen, charts, scoring, cancellationToken);
            if (band is not { } name) return PumbilityCohortRecord.Empty;

            var mine = await MyPool(mix, pool, userId, charts, scoring, cancellationToken);
            var archetypes = pool == PumbilityPool.Total
                ? ArchetypeSpread.Of(reading.Archetypes, mine.Select(m => (int)m.Score).ToArray(), mix)
                : null;
            return new PumbilityCohortRecord(name, reading.Spread.Holders, reading.Spread.BoardHolders,
                PeerLevelSpread.Of(reading.Spread, charts, mine.Select(m => m.ChartId)), reading.Split,
                reading.BoardAsOf, archetypes);
        }

        private async Task<(Name? Band, CohortReading Reading)> Cohort(MixEnum mix, PumbilityPool pool, Guid userId,
            Name? chosen, IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
            CancellationToken cancellationToken)
        {
            if (!mix.UsesPhoenix2Pumbility())
            {
                var mine = chosen ?? await _titles.GetHighestTitle(mix, userId, cancellationToken);
                if (mine is not { } title) return (null, Empty);
                return (title, await Read(mix, pool, null, title, charts, scoring));
            }

            if (chosen is { } picked)
            {
                var band = PumbilityBand.ByName(mix, pool, picked);
                if (band == null) return (null, Empty);
                return (band.Name, await Read(mix, pool, band, band.Name, charts, scoring));
            }

            var stats = await _stats.GetStats(mix, userId, cancellationToken);
            var value = pool switch
            {
                PumbilityPool.Singles => stats.SinglesRating,
                PumbilityPool.Doubles => stats.DoublesRating,
                _ => stats.SkillRating
            };

            var level = PumbilityBand.LevelOf(mix, pool, value);
            if (level == null) return (null, Empty);
            var reading = await Read(mix, pool, level, level.Name, charts, scoring);

            if (reading.Spread.Holders >= PumbilityBand.MinimumForLevel || level.Gem is not { } gem)
                return (level.Name, reading);

            var around = PumbilityBand.ByName(mix, pool, gem);
            if (around == null) return (level.Name, reading);
            return (around.Name, await Read(mix, pool, around, around.Name, charts, scoring));
        }

        private static CohortReading Empty => new(CohortLevelSpread.Empty, CohortArchetypeSpread.Empty, null, null);

        private Task<CohortReading> Read(MixEnum mix, PumbilityPool pool, PumbilityBand? band, Name title,
            IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring)
        {
            return _cache.GetOrAdd(mix, pool, title, () => Sweep(mix, pool, band, title, charts, scoring));
        }

        private async Task<CohortReading> Sweep(MixEnum mix, PumbilityPool pool, PumbilityBand? band, Name title,
            IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring)
        {
            var token = CancellationToken.None;
            var types = TypesOf(mix, pool);
            var holders = band == null
                ? (await _titles.GetUserIdsWithHighestTitle(mix, title, token)).ToHashSet()
                : (await _stats.GetPlayersInPoolBand(mix, pool, band.Floor, band.Ceiling, token)).ToHashSet();

            var records = new List<UserPhoenixScore>();
            foreach (var type in types)
                records.AddRange(await _scores.GetPlayerScoresInLevelRange(mix, holders, type,
                    PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, token));

            var (boardScores, boardTotals, boardAsOf) = band == null
                ? (Array.Empty<BoardPeerScore>(), new Dictionary<PeerVoice, double>(), (DateTimeOffset?)null)
                : await BoardHolders(mix, pool, band, types, token);

            var voices = holders.Select(PeerVoice.Account).Concat(boardTotals.Keys).ToHashSet();
            var summary = PumbilityPeerPools.Build(records, voices, charts, scoring, boardScores, boardTotals);

            var split = pool == PumbilityPool.Total
                ? PumbilityPoolSplit.Average(Priced(records, boardScores, charts, scoring).Values)
                : null;
            return new CohortReading(CohortLevelSpread.Of(summary, charts),
                CohortArchetypeSpread.Of(summary, mix), split, boardAsOf);
        }

        private async Task<(BoardPeerScore[] Scores, Dictionary<PeerVoice, double> Totals, DateTimeOffset? AsOf)>
            BoardHolders(MixEnum mix, PumbilityPool pool, PumbilityBand band, IReadOnlyList<ChartType> types,
                CancellationToken token)
        {
            var reading = await _official.GetBoardBand(mix, pool, band.Floor, band.Ceiling, token);
            var onBoard = reading?.Peers ?? Array.Empty<BoardPeerReading>();
            var voiceOf = new Dictionary<int, PeerVoice>();
            var totals = new Dictionary<PeerVoice, double>();
            foreach (var player in onBoard)
            {
                var voice = PeerVoice.FromBoard(player.BoardPlayerIds[0], player.Tag);
                totals[voice] = player.Pool;
                foreach (var id in player.BoardPlayerIds) voiceOf[id] = voice;
            }

            if (voiceOf.Count == 0) return (Array.Empty<BoardPeerScore>(), totals, null);

            var rows = new List<BoardScoreReading>();
            foreach (var type in types)
                rows.AddRange(await _official.GetBoardScores(mix, type, voiceOf.Keys.ToArray(),
                    PeerGroup.PumbilityPoolFloor, DifficultyLevel.Max, token));

            var scores = rows.Where(r => voiceOf.ContainsKey(r.BoardPlayerId))
                .GroupBy(r => (voiceOf[r.BoardPlayerId], r.ChartId))
                .Select(g => new BoardPeerScore(g.Key.Item1, g.Key.ChartId, g.Max(r => r.Score)))
                .ToArray();
            return (scores, totals, reading?.AsOf);
        }

        private static Dictionary<PeerVoice, List<PricedRecord>> Priced(IEnumerable<UserPhoenixScore> records,
            IEnumerable<BoardPeerScore> boardScores, IReadOnlyDictionary<Guid, Chart> charts,
            ScoringConfiguration scoring)
        {
            var byHolder = new Dictionary<PeerVoice, List<PricedRecord>>();

            void Add(PeerVoice voice, Chart chart, PhoenixScore score, PhoenixPlate plate, bool isBroken)
            {
                if (!byHolder.TryGetValue(voice, out var list)) byHolder[voice] = list = new List<PricedRecord>();
                list.Add(new PricedRecord(chart.Type, scoring.GetScore(chart, score, plate, isBroken)));
            }

            foreach (var record in records)
                if (charts.TryGetValue(record.ChartId, out var chart))
                    Add(PeerVoice.Account(record.UserId), chart, record.Score, record.Plate ?? PhoenixPlate.RoughGame,
                        record.IsBroken);

            foreach (var row in boardScores)
                if (charts.TryGetValue(row.ChartId, out var chart))
                    Add(row.Voice, chart, PhoenixScore.From(row.Score),
                        ScoringConfiguration.ExpectedPlateForScore(PhoenixScore.From(row.Score)), false);

            return byHolder;
        }

        private async Task<IReadOnlyList<(Guid ChartId, PhoenixScore Score)>> MyPool(MixEnum mix,
            PumbilityPool pool, Guid userId, IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
            CancellationToken cancellationToken)
        {
            var types = TypesOf(mix, pool);
            return (await _scores.GetBestScores(mix, userId, cancellationToken))
                .Where(r => r.Score != null && !r.IsBroken && charts.ContainsKey(r.ChartId)
                            && types.Contains(charts[r.ChartId].Type))
                .Select(r => (r.ChartId, Score: r.Score!.Value, Rating: scoring.GetScore(charts[r.ChartId],
                    r.Score!.Value, r.Plate ?? PhoenixPlate.RoughGame, r.IsBroken)))
                .Where(r => r.Rating > 0)
                .OrderByDescending(r => r.Rating).ThenBy(r => r.ChartId)
                .Take(PumbilityPeerPools.PoolSize)
                .Select(r => (r.ChartId, r.Score))
                .ToArray();
        }

        private static IReadOnlyList<ChartType> TypesOf(MixEnum mix, PumbilityPool pool)
        {
            return pool switch
            {
                PumbilityPool.Singles => new[] { PumbilityPools.SinglesOn(mix) },
                PumbilityPool.Doubles => new[] { PumbilityPools.DoublesOn(mix) },
                _ => PumbilityPools.TypesOn(mix)
            };
        }
    }
}
