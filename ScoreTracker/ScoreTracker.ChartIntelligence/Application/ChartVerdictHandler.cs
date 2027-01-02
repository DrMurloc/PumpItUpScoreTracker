using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class ChartVerdictHandler : IRequestHandler<GetChartVerdictQuery, IReadOnlyList<ChartVerdictFacet>>
{
    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly IMediator _mediator;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IScoreReader _scores;
    private readonly ITierListRepository _tierLists;

    public ChartVerdictHandler(IChartRepository charts, ITierListRepository tierLists, IScoreReader scores,
        IPlayerStatsReader playerStats, IMediator mediator, IMemoryCache cache, IDateTimeOffsetAccessor clock)
    {
        _charts = charts;
        _tierLists = tierLists;
        _scores = scores;
        _playerStats = playerStats;
        _mediator = mediator;
        _cache = cache;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ChartVerdictFacet>> Handle(GetChartVerdictQuery request,
        CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix("ChartVerdict", request.Mix, request.ChartId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = UntilNextRecompute();
            var inputs = await BuildInputs(request.ChartId, request.Mix, cancellationToken);
            return ChartVerdictService.ComputeFacets(inputs);
        }))!;
    }

    private TimeSpan UntilNextRecompute()
    {
        var now = _clock.Now;
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddHours(13);
        return (now < today ? today : today.AddDays(1)) - now;
    }

    private async Task<ChartVerdictInputs> BuildInputs(Guid chartId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var chart = await _charts.GetChart(mix, chartId, cancellationToken);

        var passTier = await TierCategory(mix, "Pass Count", chartId, cancellationToken);
        var scoreTier = await TierCategory(mix, "Scores", chartId, cancellationToken);
        var letters = (await _charts.GetChartLetterGradeDifficulties(mix, new[] { chartId }, cancellationToken))
            .FirstOrDefault();
        var letterPercentiles = letters?.Percentiles
            .ToDictionary(kv => kv.Key, kv => kv.Value / 100.0);

        var records = (await _scores.GetChartScores(mix, chartId, cancellationToken)).ToArray();
        var scored = records.Where(r => r.Record.Score != null).ToArray();
        var clears = scored.Where(r => !r.Record.IsBroken).ToArray();

        var buckets = (await _playerStats.GetStats(mix, records.Select(r => r.UserId).Distinct(),
                cancellationToken))
            .ToDictionary(s => s.UserId, s => (int)Math.Round(chart.Type == ChartType.Single
                ? s.SinglesCompetitiveLevel
                : s.DoublesCompetitiveLevel));

        var averagesByLevel = scored
            .Where(r => buckets.ContainsKey(r.UserId))
            .GroupBy(r => buckets[r.UserId])
            .Select(g => new LevelAverage(g.Key, g.Average(r => (double)(int)r.Record.Score!.Value)))
            .ToArray();
        var passesByLevel = clears
            .Where(r => buckets.ContainsKey(r.UserId))
            .GroupBy(r => buckets[r.UserId])
            .Select(g => new LevelPasses(g.Key, g.Count()))
            .ToArray();

        var clearScores = clears.Select(r => (int)r.Record.Score!.Value).OrderBy(s => s).ToArray();
        var medianClearScore = clearScores.Length == 0 ? (int?)null : clearScores[(clearScores.Length - 1) / 2];
        var clearPlates = clears.Where(r => r.Record.Plate != null).Select(r => r.Record.Plate!.Value).ToArray();

        var analysis = await _mediator.Send(new GetChartStepAnalysisQuery(chartId), cancellationToken);
        var badgeWeights = (analysis?.BadgeFractions ?? new Dictionary<string, decimal>())
            .ToDictionary(kv => kv.Key,
                kv => new BadgeEvidence(kv.Key, BadgeLabels.DisplayName(kv.Key), (double)kv.Value),
                StringComparer.OrdinalIgnoreCase);
        var crux = analysis?.Crux is { } c
            ? new CruxEvidence(
                c.Badges.Select(b => new BadgeEvidence(b, BadgeLabels.DisplayName(b),
                    analysis!.BadgeFractions.TryGetValue(b, out var coverage) ? (double)coverage : 0)).ToArray(),
                (double?)c.Peakiness, (double)c.Position, (double)c.DurationSeconds)
            : null;
        var durationSeconds = chart.Song.Duration.TotalSeconds;
        var tensionFraction = analysis?.TimeUnderTensionSeconds != null && durationSeconds > 0
            ? (double)analysis.TimeUnderTensionSeconds.Value / durationSeconds
            : (double?)null;

        var catalog = await _charts.GetCatalog(cancellationToken);
        var mixLevels = (catalog.Find(chartId)?.On ?? [])
            .Select(on => new MixLevel(on.Mix, on.Level, on.AddedIn)).ToArray();

        return new ChartVerdictInputs(passTier, scoreTier, letterPercentiles, averagesByLevel, passesByLevel,
            clearPlates, medianClearScore, records.Length, clears.Length, badgeWeights, tensionFraction,
            mix, chart.OriginalMix, mixLevels, crux, ReleasesIn(catalog),
            clears.Select(r => r.Record.Score!.Value).ToArray());
    }

    private async Task<TierListCategory?> TierCategory(MixEnum mix, string tierListName, Guid chartId,
        CancellationToken cancellationToken)
    {
        var entry = (await _tierLists.GetAllEntries(mix, tierListName, cancellationToken))
            .FirstOrDefault(e => e.ChartId == chartId);
        return entry?.Category;
    }

    private static IReadOnlyDictionary<MixEnum, VersionStamp> ReleasesIn(ChartCatalog catalog)
    {
        return catalog.Charts.SelectMany(chart => chart.On).Select(on => on.AddedIn).OfType<VersionStamp>()
            .GroupBy(version => version.Mix)
            .ToDictionary(mix => mix.Key, mix => mix.MinBy(version => version.SortOrder)!);
    }
}
