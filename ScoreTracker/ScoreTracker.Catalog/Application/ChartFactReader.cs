using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

[ExcludeFromCodeCoverage]
internal sealed record CommunityFacts(
    IReadOnlyDictionary<Guid, TierListCategory> PassDifficulty,
    IReadOnlyDictionary<Guid, TierListCategory> ScoreDifficulty,
    IReadOnlyDictionary<Guid, TierListCategory> CommunityVote,
    IReadOnlyDictionary<Guid, double> ScoringLevels,
    IReadOnlyDictionary<Guid, double> VoteRatings,
    IReadOnlyDictionary<Guid, ChartScoreAggregate> Aggregates);

[ExcludeFromCodeCoverage]
internal sealed record PlayerBest(bool Passed, bool IsBroken, int? PhoenixScore, PhoenixLetterGrade? PhoenixGrade,
    PhoenixPlate? PhoenixPlate, XXLetterGrade? LegacyGrade, int? LegacyScore, DateTimeOffset RecordedOn,
    JudgementCounts? Judgements);

[ExcludeFromCodeCoverage]
internal sealed record StepFacts(IReadOnlyList<string> Picks, decimal? Nps)
{
    public static readonly StepFacts None = new([], null);
}

internal sealed class ChartFactReader
{
    private const int RecountHour = 13;

    private readonly IMemoryCache _cache;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly IChartSkillMetricRepository _metrics;
    private readonly IChartDifficultyRatingRepository _ratings;
    private readonly IScoreReader _scores;
    private readonly IChartScoringLevelRepository _scoringLevels;
    private readonly ITierListRepository _tierLists;

    public ChartFactReader(IChartSkillMetricRepository metrics, ITierListRepository tierLists,
        IChartScoringLevelRepository scoringLevels, IChartDifficultyRatingRepository ratings, IScoreReader scores,
        IMemoryCache cache, IDateTimeOffsetAccessor clock)
    {
        _metrics = metrics;
        _tierLists = tierLists;
        _scoringLevels = scoringLevels;
        _ratings = ratings;
        _scores = scores;
        _cache = cache;
        _clock = clock;
    }

    public async Task<Func<Guid, StepFacts>> GetSteps(CancellationToken cancellationToken)
    {
        var metricsByChart = await _metrics.GetMetricsByChart(PiuCenterMetrics.Source, cancellationToken);
        return chartId => metricsByChart.TryGetValue(chartId, out var metrics)
            ? new StepFacts(metrics
                    .Where(m => m.MetricName.StartsWith(PiuCenterMetrics.Top3Prefix, StringComparison.Ordinal))
                    .Select(m => m.MetricName[PiuCenterMetrics.Top3Prefix.Length..])
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToArray(),
                metrics.FirstOrDefault(m => m.MetricName == PiuCenterMetrics.Nps)?.Value)
            : StepFacts.None;
    }

    public async Task<IReadOnlyDictionary<Guid, double>> GetDifficultySignals(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix("ChartSearch", mix, "DifficultySignals"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = UntilNextRecount();

            return mix.UsesLegacyScoring()
                ? (await _ratings.GetAllChartRatedDifficulties(mix, cancellationToken))
                .ToDictionary(r => r.ChartId, r => r.Difficulty)
                : (await _scoringLevels.GetScoringLevels(mix, cancellationToken))
                .ToDictionary(kv => kv.Key, kv => kv.Value);
        }))!;
    }

    public async Task<CommunityFacts> GetCommunity(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix("ChartSearch", mix, "Community"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = UntilNextRecount();

            var aggregates = (await _scores.GetChartScoreAggregates(mix, cancellationToken))
                .ToDictionary(a => a.ChartId);

            if (mix.UsesLegacyScoring())
            {
                var voteTiers = (await _tierLists.GetAllEntries(mix, "Difficulty", cancellationToken))
                    .ToDictionary(e => e.ChartId, e => e.Category);
                var voteRatings = await GetDifficultySignals(mix, cancellationToken);
                return new CommunityFacts(
                    new Dictionary<Guid, TierListCategory>(),
                    new Dictionary<Guid, TierListCategory>(),
                    voteTiers,
                    new Dictionary<Guid, double>(),
                    voteRatings,
                    aggregates);
            }

            var passTiers = (await _tierLists.GetAllEntries(mix, "Pass Count", cancellationToken))
                .ToDictionary(e => e.ChartId, e => e.Category);
            var scoreTiers = (await _tierLists.GetAllEntries(mix, "Scores", cancellationToken))
                .ToDictionary(e => e.ChartId, e => e.Category);
            var scoringLevels = await GetDifficultySignals(mix, cancellationToken);
            return new CommunityFacts(passTiers, scoreTiers,
                new Dictionary<Guid, TierListCategory>(),
                scoringLevels,
                new Dictionary<Guid, double>(),
                aggregates);
        }))!;
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerBest>> GetBests(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var bests = new Dictionary<Guid, PlayerBest>();
        if (mix.UsesLegacyScoring())
            foreach (var attempt in await _scores.GetBestXXAttempts(mix, userId, cancellationToken))
            {
                var best = attempt.BestAttempt;
                if (best == null) continue;
                bests[attempt.Chart.Id] = new PlayerBest(!best.IsBroken, best.IsBroken, null, null, null,
                    best.LetterGrade, best.Score, best.RecordedOn, null);
            }
        else
            foreach (var record in await _scores.GetBestScores(mix, userId, cancellationToken))
                bests[record.ChartId] = new PlayerBest(!record.IsBroken, record.IsBroken,
                    record.Score == null ? null : (int)record.Score.Value, record.Score?.LetterGradeFor(mix),
                    record.Plate, null, null, record.RecordedDate, record.Judgements);

        return bests;
    }

    public TimeSpan UntilNextRecount()
    {
        var now = _clock.Now;
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddHours(RecountHour);
        return (now < today ? today : today.AddDays(1)) - now;
    }
}
