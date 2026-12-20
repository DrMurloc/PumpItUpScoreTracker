using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class HardmodeSaga :
    IConsumer<HardmodeChartsRebuiltEvent>,
    IRequestHandler<GetHardmodePageQuery, HardmodePageRecord>,
    IRequestHandler<GetHardmodeBoardQuery, HardmodeBoardRecord>,
    IRequestHandler<GetHardmodeStandingQuery, HardmodeStandingRecord>,
    IRequestHandler<HardmodeSaga.RepriceHardmodePool, HardmodeSaga.HardmodeReprice>
{
    public sealed record RepriceHardmodePool(Guid UserId, MixEnum Mix,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange>? Changes = null) : IRequest<HardmodeReprice>;

    public sealed record HardmodePoolMove(double Old, double New, int Held, int? Rank, int? Field)
    {
        public static HardmodePoolMove None { get; } = new(0, 0, 0, null, null);

        public bool Gained => New > Old;
    }

    public sealed record HardmodeReprice(
        HardmodePoolMove Combined,
        HardmodePoolMove Singles,
        HardmodePoolMove Doubles,
        IReadOnlySet<Guid> Qualifying,
        IReadOnlyDictionary<Guid, int> Ranks,
        IReadOnlyDictionary<Guid, double> Gains,
        bool Persisted = false)
    {
        public static HardmodeReprice None { get; } = new(HardmodePoolMove.None, HardmodePoolMove.None,
            HardmodePoolMove.None, new HashSet<Guid>(), new Dictionary<Guid, int>(),
            new Dictionary<Guid, double>());
    }

    private const int PoolSize = 50;

    private readonly IChartRepository _charts;
    private readonly IHardmodeChartReader _hardmodeCharts;
    private readonly ILogger<HardmodeSaga> _logger;
    private readonly IHardmodeRatingRepository _ratings;
    private readonly IScoreReader _scores;

    public HardmodeSaga(IHardmodeRatingRepository ratings, IHardmodeChartReader hardmodeCharts,
        IScoreReader scores, IChartRepository charts, ILogger<HardmodeSaga> logger)
    {
        _ratings = ratings;
        _hardmodeCharts = hardmodeCharts;
        _scores = scores;
        _charts = charts;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<HardmodeChartsRebuiltEvent> context)
    {
        var mix = context.Message.Mix;
        var cancellationToken = context.CancellationToken;
        var qualifying = (await _hardmodeCharts.GetQualifyingCharts(mix, cancellationToken))
            .Select(c => c.ChartId).ToHashSet();
        if (qualifying.Count == 0)
        {
            _logger.LogInformation("Hardmode ratings skipped for {Mix}: the list is empty", mix);
            return;
        }

        var charts = (await _charts.GetCharts(mix, cancellationToken: cancellationToken))
            .Where(c => qualifying.Contains(c.Id))
            .ToDictionary(c => c.Id);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var valued = new Dictionary<Guid, List<(ChartType Type, double Value)>>();

        foreach (var chartType in new[] { ChartType.Single, ChartType.Double })
        foreach (var level in DifficultyLevel.All)
        foreach (var (userId, record) in await _scores.GetScores(mix, chartType, level, cancellationToken))
        {
            if (record.Score == null || record.IsBroken) continue;
            if (!charts.TryGetValue(record.ChartId, out var chart)) continue;
            var value = scoring.GetScore(chart, record.Score.Value,
                record.Plate ?? ScoringConfiguration.ExpectedPlateForScore(record.Score.Value), false);
            if (value <= 0) continue;
            (valued.TryGetValue(userId, out var list) ? list : valued[userId] = new()).Add((chart.Type, value));
        }

        await _ratings.Clear(mix, cancellationToken);
        var rows = valued.Select(kv => Row(kv.Key, kv.Value)).ToArray();
        await _ratings.Save(mix, rows, cancellationToken);
        _logger.LogInformation("Hardmode ratings for {Mix}: {Accounts} accounts over {Charts} charts", mix,
            rows.Length, qualifying.Count);
    }

    public async Task<HardmodeReprice> Handle(RepriceHardmodePool request,
        CancellationToken cancellationToken)
    {
        var qualifying = await _hardmodeCharts.GetQualifyingCharts(request.Mix, cancellationToken);
        if (qualifying.Count == 0) return HardmodeReprice.None;

        var before = await _ratings.Get(request.Mix, request.UserId, cancellationToken);
        var priced = await Priced(request.Mix, request.UserId, qualifying, cancellationToken);
        var after = Row(request.UserId, priced.Select(p => (p.Chart.Type, p.Value)).ToArray());

        await _ratings.Save(request.Mix, new[] { after }, cancellationToken);

        var combined = await Move(request, before?.Combined ?? 0, after.Combined, after.Held, null,
            cancellationToken);
        var singles = await Move(request, before?.Singles ?? 0, after.Singles, after.SinglesHeld,
            ChartType.Single, cancellationToken);
        var doubles = await Move(request, before?.Doubles ?? 0, after.Doubles, after.DoublesHeld,
            ChartType.Double, cancellationToken);

        var fifty = Fifty(priced, null);
        var ranks = fifty.Select((p, i) => (p.Record.ChartId, Rank: i + 1))
            .ToDictionary(x => x.ChartId, x => x.Rank);

        return new HardmodeReprice(combined, singles, doubles,
            qualifying.Select(c => c.ChartId).ToHashSet(), ranks,
            Gains(request, priced, qualifying), before != null);
    }

    private async Task<HardmodePoolMove> Move(RepriceHardmodePool request, double old, double now, int held,
        ChartType? pool, CancellationToken cancellationToken)
    {
        var standing = await _ratings.GetStanding(request.Mix, pool, request.UserId, cancellationToken);
        return new HardmodePoolMove(old, now, held, standing?.Place, standing?.Field);
    }

    private static IReadOnlyDictionary<Guid, double> Gains(RepriceHardmodePool request,
        IReadOnlyList<(RecordedPhoenixScore Record, Chart Chart, double Value)> priced,
        IReadOnlyList<HardmodeChartEntry> qualifying)
    {
        if (request.Changes == null || request.Changes.Count == 0)
            return new Dictionary<Guid, double>();

        var wanted = qualifying.Select(c => c.ChartId).ToHashSet();
        var scoring = ScoringConfiguration.PumbilityScoring(request.Mix, false);

        var prior = request.Changes
            .Where(c => wanted.Contains(c.ChartId))
            .GroupBy(c => c.ChartId)
            .ToDictionary(g => g.Key, g => g.Any(c => c.IsNewPass) ? null : g.Select(c => c.OldScore).Max());

        var attributed = priced
            .Select(p => new PumbilityAttribution.Priced(p.Record.ChartId,
                !prior.TryGetValue(p.Record.ChartId, out var old) ? p.Value
                : old == null ? null
                : scoring.GetScore(p.Chart, PhoenixScore.From(old.Value),
                    p.Record.Plate ?? ScoringConfiguration.ExpectedPlateForScore(old.Value), false),
                p.Value))
            .ToArray();

        return PumbilityAttribution.GainsPerChart(attributed, PoolSize);
    }

    public async Task<HardmodePageRecord> Handle(GetHardmodePageQuery request,
        CancellationToken cancellationToken)
    {
        var qualifying = await _hardmodeCharts.GetQualifyingCharts(request.Mix, cancellationToken);
        if (qualifying.Count == 0)
            return new HardmodePageRecord(request.Mix, request.Pool, HardmodePoolTotals.Empty,
                HardmodePoolTotals.Empty, HardmodePoolTotals.Empty, Array.Empty<PoolEntry>(),
                Array.Empty<PoolEntry>(), Array.Empty<TitleRail>(), 0);

        var priced = await Priced(request.Mix, request.UserId, qualifying, cancellationToken);

        var combined = Totals(priced, null);
        var singles = Totals(priced, ChartType.Single);
        var doubles = Totals(priced, ChartType.Double);

        var fifty = Fifty(priced, request.Pool);
        var pool = fifty
            .Select((p, i) => new PoolEntry(i + 1, p.Record.ChartId, p.Record.Score!.Value, p.Record.Plate,
                p.Record.IsBroken, p.Record.RecordedDate, p.Value))
            .ToArray();

        var held = fifty.Select(f => f.Record.ChartId).ToHashSet();
        var outside = priced
            .Where(p => !held.Contains(p.Record.ChartId))
            .OrderByDescending(p => p.Value)
            .Select((p, i) => new PoolEntry(i + 1, p.Record.ChartId, p.Record.Score!.Value, p.Record.Plate,
                p.Record.IsBroken, p.Record.RecordedDate, p.Value))
            .ToArray();

        combined = await Ranked(combined, request.Mix, null, request.UserId, cancellationToken);
        singles = await Ranked(singles, request.Mix, ChartType.Single, request.UserId, cancellationToken);
        doubles = await Ranked(doubles, request.Mix, ChartType.Double, request.UserId, cancellationToken);

        return new HardmodePageRecord(request.Mix, request.Pool, combined, singles, doubles, pool, outside,
            Rails(combined, singles, doubles, request.Mix), qualifying.Count);
    }

    public async Task<HardmodeBoardRecord> Handle(GetHardmodeBoardQuery request,
        CancellationToken cancellationToken)
    {
        return await _ratings.GetBoard(request.Mix, request.Pool, request.ViewerId, cancellationToken);
    }

    public async Task<HardmodeStandingRecord> Handle(GetHardmodeStandingQuery request,
        CancellationToken cancellationToken)
    {
        var board = await _ratings.GetBoard(request.Mix, null, request.ViewerId, cancellationToken);
        var mine = board.Rows.FirstOrDefault(r => r.UserId == request.ViewerId);
        var qualifying = await _hardmodeCharts.GetQualifyingCharts(request.Mix, cancellationToken);
        return new HardmodeStandingRecord(mine?.Hardmode ?? 0, mine?.Held ?? 0, mine?.Place, board.Rows.Count,
            qualifying.Count);
    }

    private async Task<IReadOnlyList<(RecordedPhoenixScore Record, Chart Chart, double Value)>> Priced(
        MixEnum mix, Guid userId, IReadOnlyList<HardmodeChartEntry> qualifying,
        CancellationToken cancellationToken)
    {
        var ids = qualifying.Select(c => c.ChartId).ToHashSet();
        var charts = (await _charts.GetCharts(mix, cancellationToken: cancellationToken))
            .Where(c => ids.Contains(c.Id)).ToDictionary(c => c.Id);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);

        return (await _scores.GetBestScores(mix, userId, cancellationToken))
            .Where(r => r.Score != null && !r.IsBroken && charts.ContainsKey(r.ChartId))
            .Select(r => (Record: r, Chart: charts[r.ChartId],
                Value: scoring.GetScore(charts[r.ChartId], r.Score!.Value,
                    r.Plate ?? ScoringConfiguration.ExpectedPlateForScore(r.Score!.Value), false)))
            .Where(p => p.Value > 0)
            .ToArray();
    }

    private static HardmodePoolTotals Totals(
        IReadOnlyCollection<(RecordedPhoenixScore Record, Chart Chart, double Value)> priced, ChartType? pool)
    {
        var fifty = Fifty(priced, pool);
        return new HardmodePoolTotals(Sum(fifty.Select(f => f.Value)), fifty.Count, null, null);
    }

    private static IReadOnlyList<(RecordedPhoenixScore Record, Chart Chart, double Value)> Fifty(
        IEnumerable<(RecordedPhoenixScore Record, Chart Chart, double Value)> priced, ChartType? pool)
    {
        return priced
            .Where(p => pool == null || p.Chart.Type == pool)
            .OrderByDescending(p => p.Value)
            .ThenBy(p => p.Record.ChartId)
            .Take(PoolSize)
            .ToArray();
    }

    private static double Sum(IEnumerable<double> values)
    {
        return values.Sum();
    }

    private static HardmodeRatingRow Row(Guid userId,
        IReadOnlyCollection<(ChartType Type, double Value)> valued)
    {
        var singles = valued.Where(v => v.Type == ChartType.Single).Select(v => v.Value).ToArray();
        var doubles = valued.Where(v => v.Type == ChartType.Double).Select(v => v.Value).ToArray();
        return new HardmodeRatingRow(userId,
            Top(valued.Select(v => v.Value)), Top(singles), Top(doubles),
            Math.Min(PoolSize, valued.Count), Math.Min(PoolSize, singles.Length),
            Math.Min(PoolSize, doubles.Length));
    }

    private static double Top(IEnumerable<double> values)
    {
        return values.OrderByDescending(v => v).Take(PoolSize).Sum();
    }

    private async Task<HardmodePoolTotals> Ranked(HardmodePoolTotals totals, MixEnum mix, ChartType? pool,
        Guid userId, CancellationToken cancellationToken)
    {
        var standing = await _ratings.GetStanding(mix, pool, userId, cancellationToken);
        return standing == null
            ? totals
            : totals with { Rank = standing.Value.Place, Field = standing.Value.Field };
    }

    private static IReadOnlyList<TitleRail> Rails(HardmodePoolTotals combined, HardmodePoolTotals singles,
        HardmodePoolTotals doubles, MixEnum mix)
    {
        if (mix != MixEnum.Phoenix2) return Array.Empty<TitleRail>();
        var rails = new List<TitleRail>();
        Add(PumbilityPool.Total, combined);
        Add(PumbilityPool.Singles, singles);
        Add(PumbilityPool.Doubles, doubles);
        return rails;

        void Add(PumbilityPool ladder, HardmodePoolTotals totals)
        {
            var rungs = Phoenix2TitleList.BuildList().OfType<Phoenix2PumbilityTitle>()
                .Where(t => t.Pool == ladder)
                .OrderBy(t => t.CompletionRequired)
                .ToArray();
            if (rungs.Length == 0) return;

            var held = rungs.LastOrDefault(t => t.CompletionRequired <= totals.Total);
            var next = rungs.FirstOrDefault(t => t.CompletionRequired > totals.Total);
            rails.Add(new TitleRail(ladder, totals.Total, held?.Name.ToString(),
                held?.CompletionRequired ?? 0, next?.Name.ToString(), next?.CompletionRequired,
                next == null ? 0 : next.CompletionRequired / (double)PoolSize,
                totals.Held == 0 ? 0 : totals.Total / totals.Held, null, Array.Empty<AskExample>(), null));
        }
    }
}
