using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class CohortScoreProvider
{
    private readonly IMemoryCache _cache;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IScoreReader _scores;

    public CohortScoreProvider(IPlayerStatsReader playerStats, IScoreReader scores, IMemoryCache cache)
    {
        _playerStats = playerStats;
        _scores = scores;
        _cache = cache;
    }

    public static double Bucket(double competitiveLevel)
    {
        return Math.Round(competitiveLevel * 2, MidpointRounding.AwayFromZero) / 2.0;
    }

    public async Task<IEnumerable<Guid>> GetComparablePlayers(MixEnum mix, ChartType chartType, double bucket,
        CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Mix(nameof(ScoreQualitySaga), mix, "GetComparablePlayers", bucket, chartType),
            async o =>
            {
                o.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return (await _playerStats.GetPlayersByCompetitiveRange(mix, chartType, bucket,
                    .5, cancellationToken)).ToArray().AsEnumerable();
            }) ?? Array.Empty<Guid>();
    }

    public async Task<IReadOnlyDictionary<Guid, PhoenixScore[]>> GetCohortScoresByChart(MixEnum mix,
        ChartType chartType, double bucket, ISet<Guid> chartIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, PhoenixScore[]>();
        var missing = new List<Guid>();
        foreach (var chartId in chartIds)
            if (_cache.TryGetValue(CohortScoresKey(mix, chartType, bucket, chartId),
                    out PhoenixScore[]? cached) && cached != null)
            {
                if (cached.Length > 0) result[chartId] = cached;
            }
            else
            {
                missing.Add(chartId);
            }

        if (!missing.Any()) return result;

        var players = await GetComparablePlayers(mix, chartType, bucket, cancellationToken);
        var fetched = (await _scores.GetPlayerScores(mix, players, missing, cancellationToken))
            .GroupBy(c => c.ChartId)
            .ToDictionary(g => g.Key,
                g => g.OrderBy(s => s.Score).Select(s => s.Score).ToArray());
        foreach (var chartId in missing)
        {
            var scores = fetched.TryGetValue(chartId, out var chartScores)
                ? chartScores
                : Array.Empty<PhoenixScore>();
            _cache.Set(CohortScoresKey(mix, chartType, bucket, chartId), scores, TimeSpan.FromHours(1));
            if (scores.Length > 0) result[chartId] = scores;
        }

        return result;
    }

    private static string CohortScoresKey(MixEnum mix, ChartType chartType, double bucket, Guid chartId)
    {
        return CacheKeys.Mix(nameof(ScoreQualitySaga), mix, "CohortScores", chartType, bucket, chartId);
    }
}
