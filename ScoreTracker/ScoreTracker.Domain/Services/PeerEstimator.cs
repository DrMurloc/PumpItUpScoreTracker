using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public readonly record struct PeerScore(int Score, double LevelNow, double LevelWhenSet)
{
    public double Growth => Math.Max(0.0, LevelNow - LevelWhenSet);
}

public static class PeerEstimator
{
    public const double GrowthDecayLevels = 1.0;

    public const double DefaultQuantile = Median;

    public const double Median = 0.50;

    public const int Phoenix2MinimumPeers = 5;

    public const double CompetitiveWindow = 1.0;

    public static int? Estimate(IReadOnlyCollection<PeerScore> peers,
        double growthDecayLevels = GrowthDecayLevels, double quantile = DefaultQuantile, int minimumPeers = 1)
    {
        var weighted = Weigh(peers, growthDecayLevels, minimumPeers);
        return weighted == null ? null : (int)Math.Round(WeightedQuantile(weighted, quantile));
    }

    public static PeerLadder? Ladder(IReadOnlyCollection<PeerScore> peers, IReadOnlyCollection<double> quantiles,
        double growthDecayLevels = GrowthDecayLevels, int minimumPeers = 1)
    {
        var weighted = Weigh(peers, growthDecayLevels, minimumPeers);
        if (weighted == null) return null;

        var rungs = new Dictionary<double, PhoenixScore>();
        foreach (var quantile in quantiles)
            rungs[quantile] = PhoenixScore.From((int)Math.Round(WeightedQuantile(weighted, quantile)));
        return new PeerLadder(rungs, peers.Count);
    }

    private static (double Value, double Weight)[]? Weigh(IReadOnlyCollection<PeerScore> peers,
        double growthDecayLevels, int minimumPeers)
    {
        if (peers.Count < Math.Max(1, minimumPeers)) return null;

        var weighted = peers
            .Select(p => (Value: (double)p.Score, Weight: GrowthWeight(p.Growth, growthDecayLevels)))
            .Where(p => p.Weight > 0)
            .OrderBy(p => p.Value)
            .ToArray();
        return weighted.Length == 0 ? null : weighted;
    }

    public const double LowerQuartile = 0.25;

    public const double UpperQuartile = 0.75;

    public static double GrowthWeight(double growth, double decayLevels = GrowthDecayLevels)
    {
        if (decayLevels <= 0) return 1.0;
        return Math.Exp(-Math.Max(0.0, growth) / decayLevels);
    }

    private static double WeightedQuantile((double Value, double Weight)[] sorted, double quantile)
    {
        var total = sorted.Sum(s => s.Weight);
        if (total <= 0) return sorted[^1].Value;

        var q = Math.Clamp(quantile, 0.0, 1.0);
        var cumulative = 0.0;
        var positions = new double[sorted.Length];
        for (var i = 0; i < sorted.Length; i++)
        {
            cumulative += sorted[i].Weight;
            positions[i] = (cumulative - 0.5 * sorted[i].Weight) / total;
        }

        if (q <= positions[0]) return sorted[0].Value;
        if (q >= positions[^1]) return sorted[^1].Value;

        for (var i = 1; i < sorted.Length; i++)
        {
            if (q > positions[i]) continue;
            var span = positions[i] - positions[i - 1];
            if (span <= 0) return sorted[i].Value;
            var t = (q - positions[i - 1]) / span;
            return sorted[i - 1].Value + t * (sorted[i].Value - sorted[i - 1].Value);
        }

        return sorted[^1].Value;
    }
}
