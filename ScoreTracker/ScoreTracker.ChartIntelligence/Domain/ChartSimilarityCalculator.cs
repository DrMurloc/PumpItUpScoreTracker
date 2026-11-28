namespace ScoreTracker.ChartIntelligence.Domain;

internal static class ChartSimilarityCalculator
{
    internal const double SkillWeight = 0.75;

    internal const double IntensityWeight = 0.25;

    internal const int IntensityDimensions = 3;

    private static readonly double[] IntensityWeights = { 0.20, 0.40, 0.40 };

    internal const double IntensityK = 3.0;

    internal const double CoverageGamma = 2.0;

    internal const int LevelWindow = 1;

    internal const double ScoringLevelWindow = 1.25;

    internal const int TopK = 20;

    internal const int SharedBadgeCount = 5;

    internal const double SignalFloor = 0.01;

    public static IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> BuildEdges(
        IReadOnlyList<ChartSimilarityFeatures> pool)
    {
        var intensityZ = ComputeIntensityZScores(pool);
        var candidates = pool.ToDictionary(c => c.ChartId, _ => new List<ChartSimilarityEdge>());

        for (var i = 0; i < pool.Count; i++)
        for (var j = i + 1; j < pool.Count; j++)
        {
            var a = pool[i];
            var b = pool[j];
            if (!WithinReach(a, b)) continue;
            var edge = ScorePair(a, b, intensityZ);
            if (edge == null) continue;

            candidates[a.ChartId].Add(edge with { SimilarChartId = b.ChartId });
            candidates[b.ChartId].Add(edge with { SimilarChartId = a.ChartId });
        }

        return candidates.ToDictionary(kv => kv.Key,
            kv => (IReadOnlyList<ChartSimilarityEdge>)kv.Value
                .OrderByDescending(e => e.Score)
                .Take(TopK)
                .ToArray());
    }

    public static IReadOnlyList<ChartSimilarityEdge> BuildEdgesFor(ChartSimilarityFeatures anchor,
        IReadOnlyList<ChartSimilarityFeatures> targets, IReadOnlyList<ChartSimilarityFeatures> cohort)
    {
        var intensityZ = ComputeIntensityZScores(cohort);
        if (!intensityZ.ContainsKey(anchor.ChartId)) return Array.Empty<ChartSimilarityEdge>();

        return targets
            .Where(t => intensityZ.ContainsKey(t.ChartId))
            .Select(t => ScorePair(anchor, t, intensityZ) is { } edge ? edge with { SimilarChartId = t.ChartId } : null)
            .Where(e => e != null)
            .Select(e => e!)
            .OrderByDescending(e => e.Score)
            .ToArray();
    }

    internal static bool WithinReach(ChartSimilarityFeatures a, ChartSimilarityFeatures b)
    {
        if (Math.Abs(a.Level - b.Level) > LevelWindow) return false;
        if (a.ScoringLevel is { } scoringA && b.ScoringLevel is { } scoringB)
            return Math.Abs(scoringA - scoringB) <= ScoringLevelWindow;
        return true;
    }

    private static ChartSimilarityEdge? ScorePair(ChartSimilarityFeatures a, ChartSimilarityFeatures b,
        IReadOnlyDictionary<Guid, double?[]> intensityZ)
    {
        if (a.ChartId == b.ChartId) return null;
        if (a.SongName.Equals(b.SongName)) return null;

        var skill = SkillSimilarity(a, b);
        var intensity = IntensitySimilarity(intensityZ[a.ChartId], intensityZ[b.ChartId]);
        if (skill == null || intensity == null) return null;

        var score = Math.Pow(Math.Max(skill.Score, SignalFloor), SkillWeight)
                    * Math.Pow(Math.Max(intensity.Value, SignalFloor), IntensityWeight);
        return new ChartSimilarityEdge(b.ChartId, score, skill.Score, intensity.Value, skill.SharedBadges);
    }

    internal static SkillMatch? SkillSimilarity(ChartSimilarityFeatures a, ChartSimilarityFeatures b)
    {
        if (a.BadgeCoverage.Count == 0 || b.BadgeCoverage.Count == 0) return null;
        double difference = 0, mass = 0;
        var shared = new List<SharedBadgeCoverage>();
        foreach (var badge in a.BadgeCoverage.Keys.Union(b.BadgeCoverage.Keys))
        {
            var rawA = a.BadgeCoverage.GetValueOrDefault(badge);
            var rawB = b.BadgeCoverage.GetValueOrDefault(badge);
            var coverageA = Shaped(rawA);
            var coverageB = Shaped(rawB);
            difference += Math.Abs(coverageA - coverageB);
            mass += coverageA + coverageB;
            var overlap = Math.Min(rawA, rawB);
            if (overlap > 0) shared.Add(new SharedBadgeCoverage(badge, overlap));
        }

        if (mass == 0) return null;
        return new SkillMatch(1 - difference / mass,
            shared.OrderByDescending(s => s.Coverage).ThenBy(s => s.Badge, StringComparer.Ordinal)
                .Take(SharedBadgeCount).ToArray());

        static double Shaped(double coverage)
        {
            return Math.Pow(coverage, CoverageGamma);
        }
    }

    internal sealed record SkillMatch(double Score, IReadOnlyList<SharedBadgeCoverage> SharedBadges);

    private static IReadOnlyDictionary<Guid, double?[]> ComputeIntensityZScores(
        IReadOnlyList<ChartSimilarityFeatures> pool)
    {
        var result = pool.ToDictionary(c => c.ChartId, _ => new double?[IntensityDimensions]);
        foreach (var levelGroup in pool.GroupBy(c => c.Level))
        {
            var charts = levelGroup.ToArray();
            for (var dimension = 0; dimension < IntensityDimensions; dimension++)
            {
                var values = charts.Select(c => Scalar(c, dimension)).Where(v => v != null)
                    .Select(v => v!.Value).ToArray();
                if (values.Length == 0) continue;
                var mean = values.Average();
                var std = Math.Sqrt(values.Average(v => (v - mean) * (v - mean)));
                foreach (var chart in charts)
                    if (Scalar(chart, dimension) is { } value)
                        result[chart.ChartId][dimension] = std == 0 ? 0 : (value - mean) / std;
            }
        }

        return result;

        static double? Scalar(ChartSimilarityFeatures c, int dimension)
        {
            return dimension switch
            {
                0 => c.Nps,
                1 => c.SustainFraction,
                _ => c.BurstFraction
            };
        }
    }

    private static double? IntensitySimilarity(double?[] zA, double?[] zB)
    {
        var logSum = 0.0;
        var weightTotal = 0.0;
        for (var dimension = 0; dimension < IntensityDimensions; dimension++)
        {
            if (zA[dimension] is not { } a || zB[dimension] is not { } b) continue;
            var similarity = Math.Clamp(1 - Math.Abs(a - b) / IntensityK, 0, 1);
            var weight = IntensityWeights[dimension];
            logSum += weight * Math.Log(Math.Max(similarity, SignalFloor));
            weightTotal += weight;
        }

        return weightTotal == 0 ? null : Math.Exp(logSum / weightTotal);
    }
}
