using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services.Contracts;

public readonly record struct ProjectionTarget(Guid ChartId, int Level);

public sealed record ScoreProjectionRequest(
    MixEnum Mix,
    ChartType ChartType,
    Guid UserId,
    IReadOnlyCollection<ProjectionTarget> Targets,
    double CompetitiveWindow,
    IReadOnlyDictionary<Guid, Chart>? Charts = null,
    bool RelaxFloorWhenEmpty = false,
    double? ProjectedTotal = null,
    bool ProjectedTotalIsEstimate = false,
    IReadOnlyCollection<double>? Quantiles = null)
{
    public IReadOnlyCollection<double> Rungs =>
        Quantiles is { Count: > 0 } ? Quantiles : new[] { PeerEstimator.DefaultQuantile };

    public double PrimaryQuantile => Rungs.First();
}

public enum PeerGroupKind
{
    CompetitiveBand,

    PumbilityPeers
}

public sealed record PeerGroup(PeerGroupKind Kind, double Center, double Below, double Above, int Size,
    int PoolCount, int PoolSize, bool PlacedByEstimate = false, bool AnsweredBelowFloor = false,
    int BoardSize = 0, DateTimeOffset? BoardAsOf = null)
{
    public const double PumbilityWindowBelow = 500;

    public const double PumbilityWindowAbove = 250;

    public const int PumbilityPoolSize = 50;

    public const int PumbilityProjectionGate = 20;

    public static readonly DifficultyLevel PumbilityPoolFloor = DifficultyLevel.From(10);

    public double Lowest => Center - Below;

    public double Highest => Center + Above;

    public bool IsLit => PoolSize == 0 || PoolCount >= PoolSize;

    public static PeerGroup Competitive(double level, double window, int size)
    {
        return new PeerGroup(PeerGroupKind.CompetitiveBand, level, window, window, size, 0, 0);
    }

    public static PeerGroup Pumbility(double poolOfType, int size, int poolCount,
        int poolSize = PumbilityPoolSize, bool placedByEstimate = false, int boardSize = 0,
        DateTimeOffset? boardAsOf = null)
    {
        return new PeerGroup(PeerGroupKind.PumbilityPeers, poolOfType, PumbilityWindowBelow, PumbilityWindowAbove,
            size, Math.Min(poolCount, PumbilityPoolSize), poolSize, placedByEstimate, false, boardSize, boardAsOf);
    }
}

public sealed record PeerLadder(IReadOnlyDictionary<double, PhoenixScore> Rungs, int PeerCount)
{
    public PhoenixScore At(double quantile)
    {
        if (Rungs.TryGetValue(quantile, out var exact)) return exact;
        var ordered = Rungs.OrderBy(kv => kv.Key).ToArray();
        if (quantile <= ordered[0].Key) return ordered[0].Value;
        if (quantile >= ordered[^1].Key) return ordered[^1].Value;
        for (var i = 1; i < ordered.Length; i++)
        {
            if (quantile > ordered[i].Key) continue;
            var (lowQuantile, low) = ordered[i - 1];
            var (highQuantile, high) = ordered[i];
            var t = (quantile - lowQuantile) / (highQuantile - lowQuantile);
            return PhoenixScore.From((int)Math.Round((int)low + t * ((int)high - (int)low)));
        }

        return ordered[^1].Value;
    }
}

public sealed record PeerPoolChart(int Holders, int Points, int Scored, IReadOnlyList<int> Scores)
{
    public double? PercentileOf(int score)
    {
        return Scores.Count == 0 ? null : Scores.Count(s => s < score) / (double)Scores.Count;
    }

    public PhoenixScore? ProjectedAt(double quantile)
    {
        var estimate = PeerEstimator.Estimate(Scores.Select(score => new PeerScore(score, 0, 0)).ToArray(), 0,
            quantile, PeerEstimator.Phoenix2MinimumPeers);
        return estimate == null ? null : PhoenixScore.From(estimate.Value);
    }
}

public sealed record PeerPoolSummary(
    IReadOnlySet<PeerVoice> Peers,
    IReadOnlyDictionary<PeerVoice, IReadOnlySet<Guid>> Pools,
    IReadOnlyDictionary<Guid, PeerPoolChart> Charts,
    IReadOnlyDictionary<PeerVoice, double>? BoardTotals = null,
    IReadOnlyDictionary<PeerVoice, double>? Averages = null)
{
    public IReadOnlyDictionary<PeerVoice, double> AveragesByPeer =>
        Averages ?? new Dictionary<PeerVoice, double>();

    public IReadOnlyDictionary<PeerVoice, double> TotalsFromBoard =>
        BoardTotals ?? new Dictionary<PeerVoice, double>();
}

public sealed record ScoreProjection(
    IReadOnlyDictionary<Guid, PhoenixScore> Scores,
    int PeerCount,
    double CompetitiveLevel,
    double MeanFreshness,
    PeerGroup? Group = null,
    PeerPoolSummary? PeerPools = null,
    IReadOnlyDictionary<Guid, PeerLadder>? Ladders = null)
{
    public static ScoreProjection None(double competitiveLevel = 0, PeerGroup? group = null)
    {
        return new ScoreProjection(new Dictionary<Guid, PhoenixScore>(), 0, competitiveLevel, 0, group);
    }
}

public interface IScoreProjector
{
    Task<ScoreProjection> Project(ScoreProjectionRequest request,
        CancellationToken cancellationToken);

    Task<double> CompetitiveLevel(MixEnum mix, ChartType chartType, Guid userId,
        CancellationToken cancellationToken);
}
