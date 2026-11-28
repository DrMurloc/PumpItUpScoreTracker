using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

internal static class FolderBaselineBuilder
{
    public static IReadOnlyList<ChartFolderBaseline> Build(MixEnum mix, ChartType type, int level,
        IReadOnlyCollection<ChartBadgeProfile> analyzed)
    {
        if (analyzed.Count == 0) return Array.Empty<ChartFolderBaseline>();

        var badges = analyzed.SelectMany(p => p.MentionedBadges)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var rows = badges.Select(badge =>
            {
                var coverages = analyzed.Select(p => p.CoverageOf(badge)).OrderBy(v => v).ToArray();
                var present = coverages.Count(v => v > 0);
                return new ChartFolderBaseline(mix, type, level, badge,
                    CutoffAt(coverages, ChartIdentityRules.CoreQuantile),
                    CutoffAt(coverages, ChartIdentityRules.DrenchedQuantile),
                    PresenceCutoff(coverages, present),
                    present,
                    analyzed.Count);
            })
            .ToList();

        rows.AddRange(GeometryBaselines(mix, type, level, analyzed));
        return rows;
    }

    private static IEnumerable<ChartFolderBaseline> GeometryBaselines(MixEnum mix, ChartType type, int level,
        IReadOnlyCollection<ChartBadgeProfile> analyzed)
    {
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.PadShareMid4, analyzed,
            ChartIdentityRules.WideQuantile, ChartIdentityRules.PadShareFeatureQuantile);
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.PadShareMid6, analyzed,
            ChartIdentityRules.WideQuantile, ChartIdentityRules.PadShareFeatureQuantile);
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.StanceSideOn, analyzed,
            ChartIdentityRules.WideQuantile, ChartIdentityRules.TwistHeavyQuantile);
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.StanceDiagonal, analyzed,
            ChartIdentityRules.TwistlessDiagonalQuantile, ChartIdentityRules.TwistHeavyQuantile);
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.TimeUnderTension, analyzed,
            ChartIdentityRules.WideQuantile, ChartIdentityRules.TwistHeavyQuantile);
        yield return GeometryRow(mix, type, level, PiuCenterMetrics.HoldShare, analyzed,
            ChartIdentityRules.FewHoldsQuantile, ChartIdentityRules.HoldHeavyQuantile);
        yield return SpeedRow(mix, type, level, analyzed);
    }

    private static ChartFolderBaseline SpeedRow(MixEnum mix, ChartType type, int level,
        IReadOnlyCollection<ChartBadgeProfile> analyzed)
    {
        var speeds = analyzed.Select(p => p.GeometryOf(PiuCenterMetrics.Nps))
            .Where(v => v is > 0)
            .Select(v => v!.Value)
            .ToArray();
        if (speeds.Length < 2)
            return new ChartFolderBaseline(mix, type, level, PiuCenterMetrics.Nps, 0m, 0m, 0m,
                speeds.Length, analyzed.Count);

        var mean = speeds.Average();
        var variance = speeds.Sum(v => (v - mean) * (v - mean)) / (speeds.Length - 1);
        var deviation = (decimal)Math.Sqrt((double)variance);
        var reach = deviation * (decimal)ChartIdentityRules.SpeedIdentityZ;
        return new ChartFolderBaseline(mix, type, level, PiuCenterMetrics.Nps,
            mean - reach, mean + reach, 0m, speeds.Length, analyzed.Count);
    }

    private static ChartFolderBaseline GeometryRow(MixEnum mix, ChartType type, int level, string metric,
        IReadOnlyCollection<ChartBadgeProfile> analyzed, double lowQuantile, double highQuantile)
    {
        var measured = analyzed.Select(p => p.GeometryOf(metric))
            .Where(v => v != null)
            .Select(v => v!.Value)
            .OrderBy(v => v)
            .ToArray();
        return new ChartFolderBaseline(mix, type, level, metric,
            measured.Length == 0 ? 0m : CutoffAt(measured, lowQuantile),
            measured.Length == 0 ? 0m : CutoffAt(measured, highQuantile),
            0m, measured.Length, analyzed.Count);
    }

    private static decimal PresenceCutoff(decimal[] sortedCoverages, int presentCount)
    {
        if (presentCount == 0) return 0m;
        var allowed = ChartIdentityRules.AllowedShare((double)presentCount / sortedCoverages.Length);
        var passes = Math.Clamp((int)Math.Ceiling(allowed * sortedCoverages.Length), 1, presentCount);
        return sortedCoverages[sortedCoverages.Length - passes];
    }

    private static decimal CutoffAt(decimal[] sortedCoverages, double quantile)
    {
        var rank = (int)Math.Ceiling(quantile * sortedCoverages.Length);
        return sortedCoverages[Math.Clamp(rank - 1, 0, sortedCoverages.Length - 1)];
    }
}
