using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed class PumbilityPageSaga :
        IRequestHandler<GetPumbilityPageQuery, PumbilityPageRecord>,
        IRequestHandler<ProjectPhoenix2CarryoverQuery, Phoenix2CarryoverRecord>
    {
        private const int PoolSize = 50;

        private const int WaitingRoomSize = 6;

        private const int CandidateDepth = 200;

        private const int MaxTargets = 100;

        private readonly IMediator _mediator;
        private readonly IScoreReader _scores;

        public PumbilityPageSaga(IMediator mediator, IScoreReader scores)
        {
            _mediator = mediator;
            _scores = scores;
        }

        public async Task<PumbilityPageRecord> Handle(GetPumbilityPageQuery request,
            CancellationToken cancellationToken)
        {
            var mix = request.Mix;
            var charts = (await _mediator.Send(new GetChartsQuery(mix), cancellationToken))
                .ToDictionary(c => c.Id);
            var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

            var ranked = (await _mediator.Send(
                    new GetTop50ForPlayerQuery(request.UserId, request.Pool, PoolSize + WaitingRoomSize, mix),
                    cancellationToken))
                .Where(s => s.Score != null && charts.ContainsKey(s.ChartId))
                .Select(s => (Score: s, Value: scoring.GetScore(charts[s.ChartId], s.Score!.Value,
                    s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)))
                .OrderByDescending(x => x.Value)
                .ToArray();

            var pool = ranked.Take(PoolSize)
                .Select((x, i) => new PoolEntry(i + 1, x.Score.ChartId, x.Score.Score!.Value, x.Score.Plate,
                    x.Score.IsBroken, x.Score.RecordedDate, x.Value))
                .ToArray();
            var waiting = ranked.Skip(PoolSize).Take(WaitingRoomSize)
                .Select((x, i) => new PoolEntry(PoolSize + i + 1, x.Score.ChartId, x.Score.Score!.Value,
                    x.Score.Plate, x.Score.IsBroken, x.Score.RecordedDate, x.Value))
                .ToArray();

            var full = pool.Length >= PoolSize;
            var bar = full ? pool[^1].Value : (double?)null;
            var barChart = full ? pool[^1].ChartId : (Guid?)null;

            var projection = await _mediator.Send(
                new ProjectPumbilityGainsQuery(request.UserId, mix, request.Pool, request.Energy), cancellationToken);
            var mine = (await _scores.GetBestScores(mix, request.UserId, cancellationToken))
                .Where(s => s.Score != null)
                .ToDictionary(s => s.ChartId);

            var targets = projection.ProjectedGains
                .Where(kv => charts.ContainsKey(kv.Key))
                .Select(kv => new PumbilityTarget(kv.Key,
                    projection.ExpectedScores[kv.Key],
                    kv.Value,
                    mine.TryGetValue(kv.Key, out var held) ? held.Score : null,
                    mine.TryGetValue(kv.Key, out var broken) && broken.IsBroken,
                    projection.ChartDifficulty.TryGetValue(kv.Key, out var d) ? d : null,
                    TargetSource.Peers))
                .ToDictionary(t => t.ChartId);

            if (mix == MixEnum.Phoenix2)
                foreach (var carried in await CarryoverTargets(request.UserId, request.Pool, charts,
                             bar, scoring, projection, mine, cancellationToken))
                    if (!targets.TryGetValue(carried.ChartId, out var estimate)
                        || ProjectedBest.RaisesScore(carried.Projected, mine.GetValueOrDefault(carried.ChartId))
                        || carried.Gain >= estimate.Gain)
                        targets[carried.ChartId] = carried;

            var top = targets.Values
                .OrderByDescending(t => t.Gain)
                .Take(MaxTargets)
                .ToArray();

            var reachable = new Dictionary<Guid, double>();
            foreach (var (chartId, score) in mine)
                if (charts.ContainsKey(chartId))
                    reachable[chartId] = scoring.GetScore(charts[chartId], score.Score!.Value,
                        score.Plate ?? PhoenixPlate.RoughGame, score.IsBroken);
            foreach (var target in targets.Values)
            {
                var held = mine.GetValueOrDefault(target.ChartId);
                var plate = target.ProjectedPlate ?? ProjectedBest.PeerPlate(target.Projected, held);
                var projected = ProjectedBest.Value(scoring, charts[target.ChartId], target.Projected, plate, held);
                if (projected > reachable.GetValueOrDefault(target.ChartId))
                    reachable[target.ChartId] = projected;
            }

            var total = pool.Sum(p => p.Value);
            var totals = await PoolTotalsFor(request.UserId, mix, request.Pool, total, bar, pool.Length,
                charts, scoring, reachable, cancellationToken);

            return new PumbilityPageRecord(mix, request.Pool, total, bar, barChart,
                pool, waiting, top, Breakdown(pool, charts, scoring), totals?.Totals,
                totals?.Rails ?? Array.Empty<TitleRail>(),
                projection.Peers,
                request.Energy);
        }

        private static IReadOnlyList<ProjectedTitle> ProjectedTitles(
            IReadOnlyList<RecordedPhoenixScore> everyScore, Func<Guid, Chart> priced,
            ScoringConfiguration p2Scoring)
        {
            var repriced = everyScore
                .Select(s => (Chart: priced(s.ChartId),
                    Value: p2Scoring.GetScore(priced(s.ChartId), s.Score!.Value,
                        s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)))
                .Where(x => x.Value > 0)
                .ToArray();

            var ladders = Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>()
                .GroupBy(t => t.Pool)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.CompletionRequired).ToArray());

            return new[]
                {
                    (PumbilityPool.Total, (ChartType?)null),
                    (PumbilityPool.Singles, ChartType.Single),
                    (PumbilityPool.Doubles, ChartType.Double)
                }
                .Select(x =>
                {
                    var value = repriced
                        .Where(r => x.Item2 == null || r.Chart.Type == x.Item2)
                        .OrderByDescending(r => r.Value)
                        .Take(PoolSize)
                        .Sum(r => r.Value);

                    var ladder = ladders.TryGetValue(x.Item1, out var rungs) ? rungs : Array.Empty<Phoenix2PumbilityTitle>();
                    var held = ladder.LastOrDefault(t => t.CompletionRequired <= value);
                    var next = ladder.FirstOrDefault(t => t.CompletionRequired > value);

                    return new ProjectedTitle(x.Item1, value, held?.Name.ToString(), next?.CompletionRequired);
                })
                .ToArray();
        }

        private async Task<(PoolTotals Totals, IReadOnlyList<TitleRail> Rails)?> PoolTotalsFor(Guid userId,
            MixEnum mix, ChartType? scope, double scopeTotal, double? scopeBar, int scopeCount,
            IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring,
            IReadOnlyDictionary<Guid, double> reachable, CancellationToken cancellationToken)
        {
            if (!mix.UsesPhoenix2Pumbility()) return null;
            var singlesType = PumbilityPools.SinglesOn(mix);
            var doublesType = PumbilityPools.DoublesOn(mix);

            async Task<(double Total, double? Bar, int Count)> PoolFor(ChartType? type)
            {
                if (type == scope) return (scopeTotal, scopeBar, scopeCount);

                var values = (await _mediator.Send(new GetTop50ForPlayerQuery(userId, type, PoolSize, mix),
                        cancellationToken))
                    .Where(s => s.Score != null && charts.ContainsKey(s.ChartId))
                    .Select(s => scoring.GetScore(charts[s.ChartId], s.Score!.Value,
                        s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken))
                    .OrderByDescending(v => v)
                    .ToArray();

                return (values.Sum(), values.Length >= PoolSize ? values[^1] : null, values.Length);
            }

            var all = await PoolFor(null);
            var singles = await PoolFor(singlesType);
            var doubles = await PoolFor(doublesType);

            var ladders = PumbilityLadders.For(mix)
                .GroupBy(t => t.Pool)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.CompletionRequired).ToArray());

            var rail = scope == singlesType ? Rail(PumbilityPool.Singles, singles, singlesType, singlesType)
                : scope == doublesType ? Rail(PumbilityPool.Doubles, doubles, doublesType, doublesType)
                : Rail(PumbilityPool.Total, all, singlesType, null);

            return (new PoolTotals(all.Total, singles.Total, doubles.Total),
                rail == null ? Array.Empty<TitleRail>() : new[] { rail });

            TitleRail? Rail(PumbilityPool pool, (double Total, double? Bar, int Count) figures,
                ChartType exampleType, ChartType? exampleScope)
            {
                if (!ladders.TryGetValue(pool, out var ladder) || ladder.Length == 0) return null;

                var held = ladder.LastOrDefault(t => t.CompletionRequired <= figures.Total);
                var next = ladder.FirstOrDefault(t => t.CompletionRequired > figures.Total);

                var ask = next == null ? 0 : next.CompletionRequired / (double)PoolSize;
                var examples = next == null
                    ? Array.Empty<AskExample>()
                    : AskExamples(scoring, exampleType, ask);

                var projectable = reachable
                    .Where(kv => exampleScope == null || charts[kv.Key].Type == exampleScope)
                    .Select(kv => kv.Value)
                    .Where(v => v > 0)
                    .OrderByDescending(v => v)
                    .Take(PoolSize)
                    .ToArray();

                return new TitleRail(pool, figures.Total, held?.Name.ToString(),
                    held?.CompletionRequired ?? 0, next?.Name.ToString(), next?.CompletionRequired,
                    ask, figures.Count == 0 ? 0 : figures.Total / figures.Count, figures.Bar, examples,
                    projectable.Length == 0 ? null : projectable.Sum() / (double)PoolSize);
            }
        }

        private static readonly PhoenixLetterGrade[] ReferenceGrades =
            { PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.AAA, PhoenixLetterGrade.A };

        private static AskExample[] AskExamples(ScoringConfiguration scoring, ChartType type, double ask)
        {
            if (ask <= 0) return Array.Empty<AskExample>();

            return ReferenceGrades
                .Select(grade =>
                {
                    var score = grade.GetMinimumScoreFor(scoring.Mix);
                    var level = DifficultyLevel.All
                        .OrderBy(l => (int)l)
                        .Cast<DifficultyLevel?>()
                        .FirstOrDefault(l => scoring.GetScore(type, l!.Value, score,
                            PhoenixPlate.RoughGame) >= ask);
                    return level == null ? null : new AskExample(grade, level.Value, type);
                })
                .Where(e => e != null)
                .Select(e => e!)
                .ToArray();
        }

        private static PoolBreakdown Breakdown(IReadOnlyList<PoolEntry> pool,
            IReadOnlyDictionary<Guid, Chart> charts, ScoringConfiguration scoring)
        {
            var split = default(ScoreContribution);
            var headroom = 0d;
            foreach (var entry in pool)
            {
                var chart = charts[entry.ChartId];
                var plate = entry.Plate ?? PhoenixPlate.RoughGame;
                split += scoring.Decompose(chart, entry.Score, plate, entry.IsBroken);
                headroom += scoring.PlateHeadroom(chart, entry.Score, plate, entry.IsBroken);
            }

            return new PoolBreakdown(Math.Round(split.Base, 2), Math.Round(split.FromGrade, 2),
                Math.Round(split.FromPlate, 2), Math.Round(headroom, 2));
        }

        private async Task<IReadOnlyList<PumbilityTarget>> CarryoverTargets(Guid userId, ChartType? poolScope,
            IReadOnlyDictionary<Guid, Chart> charts, double? bar, ScoringConfiguration scoring,
            PumbilityProjection projection, IReadOnlyDictionary<Guid, RecordedPhoenixScore> mine,
            CancellationToken cancellationToken)
        {
            var carryover = await Handle(new ProjectPhoenix2CarryoverQuery(userId, poolScope), cancellationToken);
            var bottom = bar ?? 0;

            double Standing(Guid chartId)
            {
                if (!mine.TryGetValue(chartId, out var held) || held.Score == null || held.IsBroken) return 0;
                return scoring.GetScore(charts[chartId], held.Score.Value,
                    held.Plate ?? PhoenixPlate.RoughGame, held.IsBroken);
            }

            return carryover.Entries.Concat(carryover.Candidates)
                .Where(e => e.AvailableInPhoenix2 && charts.ContainsKey(e.ChartId))
                .Select(e => (Entry: e, Plate: e.Phoenix1Plate ?? PhoenixPlate.RoughGame))
                .Select(x => new
                {
                    x.Entry,
                    x.Plate,
                    Gain = ProjectedBest.Value(scoring, charts[x.Entry.ChartId], x.Entry.Phoenix1Score, x.Plate,
                               mine.GetValueOrDefault(x.Entry.ChartId))
                           - Math.Max(Standing(x.Entry.ChartId), bottom)
                })
                .Where(x => x.Gain > 0)
                .Select(x => new PumbilityTarget(x.Entry.ChartId,
                    x.Entry.Phoenix1Score,
                    x.Gain,
                    mine.TryGetValue(x.Entry.ChartId, out var held) ? held.Score : null,
                    mine.TryGetValue(x.Entry.ChartId, out var broken) && broken.IsBroken,
                    projection.ChartDifficulty.TryGetValue(x.Entry.ChartId, out var d) ? d : null,
                    TargetSource.Phoenix1,
                    x.Plate))
                .OrderByDescending(t => t.Gain)
                .Take(MaxTargets)
                .ToArray();
        }

        public async Task<Phoenix2CarryoverRecord> Handle(ProjectPhoenix2CarryoverQuery request,
            CancellationToken cancellationToken)
        {
            var phoenixCharts = (await _mediator.Send(new GetChartsQuery(MixEnum.Phoenix), cancellationToken))
                .ToDictionary(c => c.Id);
            var phoenix2Charts = (await _mediator.Send(new GetChartsQuery(MixEnum.Phoenix2), cancellationToken))
                .ToDictionary(c => c.Id);

            var p1Scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false);
            var p2Scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

            Chart Priced(Guid chartId)
            {
                return phoenix2Charts.TryGetValue(chartId, out var here) ? here : phoenixCharts[chartId];
            }

            var everyPhoenixScore =
                (await _scores.GetBestScores(MixEnum.Phoenix, request.UserId, cancellationToken))
                .Where(s => s is { Score: not null, IsBroken: false } && phoenixCharts.ContainsKey(s.ChartId))
                .ToArray();
            var phoenixScores = everyPhoenixScore
                .Where(s => request.Pool == null || phoenixCharts[s.ChartId].Type == request.Pool)
                .ToArray();
            var phoenix2Scores = (await _scores.GetBestScores(MixEnum.Phoenix2, request.UserId, cancellationToken))
                .Where(s => s is { Score: not null, IsBroken: false })
                .ToDictionary(s => s.ChartId, s => s.Score!.Value);

            var ranked = phoenixScores
                .Select(s => (Score: s, Chart: Priced(s.ChartId),
                    Value: p2Scoring.GetScore(Priced(s.ChartId), s.Score!.Value,
                        s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)))
                .Where(x => x.Value > 0)
                .OrderByDescending(x => x.Value)
                .Take(CandidateDepth)
                .ToArray();
            var repriced = ranked.Take(PoolSize).ToArray();

            var phoenix1Pool = phoenixScores
                .Select(s => (Chart: phoenixCharts[s.ChartId],
                    Value: p1Scoring.GetScore(phoenixCharts[s.ChartId], s.Score!.Value,
                        s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)))
                .Where(x => x.Value > 0)
                .OrderByDescending(x => x.Value)
                .Take(PoolSize)
                .ToArray();

            CarryoverEntry Entry((RecordedPhoenixScore Score, Chart Chart, double Value) x, int index)
            {
                return new CarryoverEntry(index + 1, x.Score.ChartId, x.Score.Score!.Value,
                    x.Score.Score!.Value.LetterGradeFor(MixEnum.Phoenix),
                    x.Value,
                    phoenix2Scores.TryGetValue(x.Score.ChartId, out var here) ? here : null,
                    phoenix2Charts.ContainsKey(x.Score.ChartId),
                    x.Score.Plate);
            }

            var entries = repriced.Select(Entry).ToArray();
            var candidates = ranked.Skip(PoolSize)
                .Select((x, i) => Entry(x, PoolSize + i))
                .ToArray();

            return new Phoenix2CarryoverRecord(
                repriced.Sum(x => x.Value),
                repriced.Length >= PoolSize ? repriced.Min(x => x.Value) : 0,
                phoenix2Scores.Count,
                entries.Count(e => e.Phoenix2Score == null),
                ProjectedTitles(everyPhoenixScore, Priced, p2Scoring),
                repriced.Count(x => x.Chart.Type == ChartType.Single),
                repriced.Count(x => x.Chart.Type == ChartType.Double),
                phoenix1Pool.Count(x => x.Chart.Type == ChartType.Single),
                phoenix1Pool.Count(x => x.Chart.Type == ChartType.Double),
                entries,
                candidates);
        }
    }
}
