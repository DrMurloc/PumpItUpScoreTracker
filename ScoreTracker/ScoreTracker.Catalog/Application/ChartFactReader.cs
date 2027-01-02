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
    IReadOnlyDictionary<Guid, double> VoteRatings);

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
                    voteRatings);
            }

            var passTiers = (await _tierLists.GetAllEntries(mix, "Pass Count", cancellationToken))
                .ToDictionary(e => e.ChartId, e => e.Category);
            var scoreTiers = (await _tierLists.GetAllEntries(mix, "Scores", cancellationToken))
                .ToDictionary(e => e.ChartId, e => e.Category);
            var scoringLevels = await GetDifficultySignals(mix, cancellationToken);
            return new CommunityFacts(passTiers, scoreTiers,
                new Dictionary<Guid, TierListCategory>(),
                scoringLevels,
                new Dictionary<Guid, double>());
        }))!;
    }

    public async Task<IReadOnlyDictionary<Guid, ChartScoreAggregate>> GetEveryScoreCount(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix("ChartSearch", mix, "ScoreCounts"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = UntilNextRecount();

            return (await _scores.GetChartScoreAggregates(mix, cancellationToken)).ToDictionary(a => a.ChartId);
        }))!;
    }

    public async Task<IReadOnlyDictionary<Guid, ChartScoreAggregate>> GetEveryPlayerCount(MixEnum mix,
        CancellationToken cancellationToken)
    {
        if (!mix.UsesLegacyScoring()) return await GetEveryScoreCount(mix, cancellationToken);
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix("ChartSearch", mix, "PlayersWithALetter"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = UntilNextRecount();

            return (await _scores.GetLegacyPlayerCounts(mix, cancellationToken)).ToDictionary(a => a.ChartId);
        }))!;
    }

    public async Task<IReadOnlyDictionary<Guid, ChartScoreAggregate>> CountScores(MixEnum mix,
        IReadOnlyCollection<Guid> chartIds, CancellationToken cancellationToken)
    {
        return (await _scores.GetChartScoreAggregates(mix, chartIds, cancellationToken))
            .ToDictionary(a => a.ChartId);
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerBest>> GetBests(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        return (await GetBests([mix], userId, cancellationToken))[mix];
    }

    public async Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>>> GetBests(
        IReadOnlyCollection<MixEnum> mixes, Guid userId, CancellationToken cancellationToken)
    {
        var bests = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>>();
        var withLetters = mixes.Where(mix => mix.UsesLegacyScoring()).ToArray();
        if (withLetters.Length > 0)
            foreach (var (mix, letters) in await _scores.GetLegacyBests(withLetters, userId, cancellationToken))
                bests[mix] = letters.ToDictionary(best => best.Key, best => new PlayerBest(!best.Value.IsBroken,
                    best.Value.IsBroken, null, null, null, best.Value.LetterGrade, best.Value.Score,
                    best.Value.RecordedOn, null));
        foreach (var mix in mixes.Except(withLetters))
        {
            var scored = new Dictionary<Guid, PlayerBest>();
            foreach (var record in await _scores.GetBestScores(mix, userId, cancellationToken))
                scored[record.ChartId] = new PlayerBest(!record.IsBroken, record.IsBroken,
                    record.Score == null ? null : (int)record.Score.Value, record.Score?.LetterGradeFor(mix),
                    record.Plate, null, null, record.RecordedDate, record.Judgements);
            bests[mix] = scored;
        }

        return bests;
    }

    public TimeSpan UntilNextRecount()
    {
        return UntilNextRecount(_clock.Now);
    }

    public static TimeSpan UntilNextRecount(DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddHours(RecountHour);
        return (now < today ? today : today.AddDays(1)) - now;
    }
}
