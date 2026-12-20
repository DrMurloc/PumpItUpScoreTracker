namespace ScoreTracker.Catalog.Domain;

internal sealed record ChartBadgeProfile(
    Guid ChartId,
    IReadOnlyDictionary<string, decimal> Coverage,
    IReadOnlyDictionary<string, int> DominanceRank,
    decimal? CruxPeakiness,
    IReadOnlyList<string> CruxBadges,
    decimal? CruxDuration = null,
    IReadOnlyDictionary<string, decimal>? Geometry = null)
{
    public bool HoldsAreCredible { get; init; } = true;

    public decimal? GeometryOf(string metric)
    {
        return Geometry != null && Geometry.TryGetValue(metric, out var value) ? value : null;
    }

    public ChartBadgeProfile WithNoteCount(int? noteCount)
    {
        if (noteCount is not > 0) return this;
        if (GeometryOf(PiuCenterMetrics.TapRows) is not { } taps) return this;
        var derived = noteCount.Value - taps;
        if (derived < 0) return this;

        var geometry = Geometry == null
            ? new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, decimal>(Geometry, StringComparer.OrdinalIgnoreCase);
        geometry[PiuCenterMetrics.HoldShare] = derived / noteCount.Value;

        var fileTicks = GeometryOf(PiuCenterMetrics.HoldTicks);
        return this with
        {
            Geometry = geometry,
            HoldsAreCredible = fileTicks == null ||
                               derived <= fileTicks.Value * ChartIdentityRules.HoldTrustMultiple
        };
    }

    public bool LimbReadsAreCredible =>
        GeometryOf(PiuCenterMetrics.RepeatedPanelShare) is not { } share ||
        share >= (decimal)ChartIdentityRules.MinimumRepeatedPanelShare;

    public bool BracketsAreCredible =>
        GeometryOf(PiuCenterMetrics.BracketRowShare) is not { } share ||
        share >= (decimal)ChartIdentityRules.MinimumBracketRowShare;

    public IEnumerable<string> PresentBadges(IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        return Coverage.Where(kv => HasQualifiedPresence(kv.Key, folder)).Select(kv => kv.Key)
            .Concat(DominanceRank.Keys.Where(ChartIdentityRules.IsWholeChartBadge))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public decimal CoverageOf(string badge)
    {
        return Coverage.TryGetValue(badge, out var value) ? value : 0m;
    }

    public bool HasQualifiedPresence(string badge, IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        if (ChartIdentityRules.IsWholeChartBadge(badge)) return DominanceRank.ContainsKey(badge);
        var coverage = CoverageOf(badge);
        return folder.TryGetValue(badge, out var baseline)
            ? baseline.IsPresent(coverage)
            : coverage >= ChartIdentityRules.FallbackQualifyingCoverage;
    }

    public IEnumerable<string> MentionedBadges =>
        Coverage.Keys.Concat(DominanceRank.Keys).Distinct(StringComparer.OrdinalIgnoreCase);

    public static ChartBadgeProfile From(Guid chartId, IEnumerable<ChartSkillMetric> metrics)
    {
        var coverage = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var dominance = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var cruxRanks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var geometry = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        decimal? peakiness = null;
        decimal? duration = null;

        foreach (var metric in metrics)
            if (metric.MetricName.StartsWith(PiuCenterMetrics.BadgeFractionPrefix, StringComparison.Ordinal))
                coverage[metric.MetricName[PiuCenterMetrics.BadgeFractionPrefix.Length..]] = metric.Value;
            else if (metric.MetricName.StartsWith(PiuCenterMetrics.Top3Prefix, StringComparison.Ordinal))
                dominance[metric.MetricName[PiuCenterMetrics.Top3Prefix.Length..]] = (int)metric.Value;
            else if (metric.MetricName.StartsWith(PiuCenterMetrics.CruxBadgePrefix, StringComparison.Ordinal))
                cruxRanks[metric.MetricName[PiuCenterMetrics.CruxBadgePrefix.Length..]] = (int)metric.Value;
            else if (metric.MetricName == PiuCenterMetrics.CruxPeakiness) peakiness = metric.Value;
            else if (metric.MetricName == PiuCenterMetrics.CruxDuration) duration = metric.Value;
            else if (GeometryMetrics.Contains(metric.MetricName)) geometry[metric.MetricName] = metric.Value;

        return new ChartBadgeProfile(chartId, coverage, dominance, peakiness,
            cruxRanks.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToArray(), duration, geometry);
    }

    private static readonly IReadOnlySet<string> GeometryMetrics = new HashSet<string>(StringComparer.Ordinal)
    {
        PiuCenterMetrics.PadShareMid4, PiuCenterMetrics.PadShareMid6, PiuCenterMetrics.StanceDiagonal,
        PiuCenterMetrics.StanceSideOn, PiuCenterMetrics.StanceCrossed, PiuCenterMetrics.BracketRowShare,
        PiuCenterMetrics.RepeatedPanelShare, PiuCenterMetrics.SustainTime,
        PiuCenterMetrics.TimeUnderTension, PiuCenterMetrics.Nps, PiuCenterMetrics.ChartSpan,
        PiuCenterMetrics.TapRows, PiuCenterMetrics.HoldTicks
    };
}
