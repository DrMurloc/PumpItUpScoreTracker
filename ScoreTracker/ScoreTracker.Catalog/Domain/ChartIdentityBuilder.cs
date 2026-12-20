using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain;

internal static class ChartIdentityBuilder
{
    public static IReadOnlyList<IdentityChipRecord> Build(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        var present = profile.PresentBadges(folder)
            .Where(b => !ChartIdentityRules.IsBracketFamily(b) || profile.BracketsAreCredible)
            .Where(b => !ChartIdentityRules.IsLimbPredicted(b) || profile.LimbReadsAreCredible)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var identity = new List<IdentityChipRecord>();
        var claimed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Width(profile, folder) is { } width) identity.Add(width);
        if (Twist(profile, folder) is { } twist) identity.Add(twist);
        if (Speed(profile, folder) is { } speed) identity.Add(speed);
        if (Holds(profile, folder) is { } holds) identity.Add(holds);
        if (LongestRun(profile) is { } run) identity.Add(run);

        foreach (var badge in present
                     .Where(b => !ChartIdentityRules.IsWholeChartBadge(b))
                     .Where(b => folder.TryGetValue(b, out var baseline) && baseline.IsUniqueInFolder
                         && ClearsClaimBar(profile, folder, b))
                     .OrderBy(b => folder[b].PresentCount)
                     .ThenBy(b => b, StringComparer.OrdinalIgnoreCase)
                     .Take(ChartIdentityRules.MaxUniqueChips))
        {
            identity.Add(Chip(IdentityChipKind.Unique, IdentityTier.Identity, badge, Coverage(profile, badge)));
            claimed.Add(badge);
        }

        foreach (var badge in present
                     .Where(b => !claimed.Contains(b) && !ChartIdentityRules.IsPadGeographyBadge(b)
                                 && !ChartIdentityRules.IsWholeChartBadge(b))
                     .Where(b => folder.TryGetValue(b, out var baseline)
                                 && baseline.IsDrenched(profile.CoverageOf(b)))
                     .OrderByDescending(b => Margin(profile, folder, b))
                     .ThenBy(b => b, StringComparer.OrdinalIgnoreCase))
        {
            identity.Add(Chip(IdentityChipKind.Core, IdentityTier.Identity, badge, Coverage(profile, badge)));
            claimed.Add(badge);
        }

        if (present.Contains("sustained") && IsExtremeSustain(profile, folder))
        {
            identity.Add(Chip(IdentityChipKind.Core, IdentityTier.Identity, "sustained", null));
            claimed.Add("sustained");
        }

        var peakiness = profile.CruxPeakiness;
        if (peakiness >= ChartIdentityRules.SpikePeakiness)
            identity.Add(new IdentityChipRecord(IdentityChipKind.Spike, IdentityTier.Identity,
                string.Empty, string.Empty, null, peakiness));

        if (HardSection(profile, claimed, present) is { } hardSection) identity.Add(hardSection);

        foreach (var badge in profile.DominanceRank
                     .OrderBy(kv => kv.Value)
                     .Select(kv => kv.Key)
                     .Where(b => !claimed.Contains(b))
                     .Where(b => !ChartIdentityRules.IsPadGeographyBadge(b))
                     .Where(b => !ChartIdentityRules.IsBracketFamily(b) || profile.BracketsAreCredible)
                     .Where(b => !ChartIdentityRules.IsLimbPredicted(b) || profile.LimbReadsAreCredible)
                     .Where(b => !b.Equals("sustained", StringComparison.OrdinalIgnoreCase)
                                 || IsExtremeSustain(profile, folder)))
        {
            identity.Add(Chip(IdentityChipKind.Core, IdentityTier.Identity, badge, Coverage(profile, badge)));
            claimed.Add(badge);
            present.Remove(badge);
        }

        var features = present
            .Where(b => !claimed.Contains(b))
            .OrderByDescending(b => Margin(profile, folder, b))
            .ThenBy(b => b, StringComparer.OrdinalIgnoreCase)
            .Select(b => Chip(IdentityChipKind.Core, IdentityTier.Feature, b, Coverage(profile, b)))
            .ToList();

        features.AddRange(PadGeographyFeatures(profile, folder));

        var chips = identity.Concat(features).ToList();

        if (chips.Count == 0)
            chips.AddRange(profile.DominanceRank
                .OrderBy(kv => kv.Value)
                .Take(ChartIdentityRules.MaxFallbackChips)
                .Select(kv => Chip(IdentityChipKind.Fallback, IdentityTier.Feature, kv.Key, null)));

        return chips;
    }

    private static IdentityChipRecord? Width(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        var mid4 = profile.GeometryOf(PiuCenterMetrics.PadShareMid4);
        var mid6 = profile.GeometryOf(PiuCenterMetrics.PadShareMid6);
        if (mid6 == null) return null;

        if (mid4 >= (decimal)ChartIdentityRules.WidthConfinedShare)
            return Geometry(IdentityChipKind.Width, IdentityClaimKeys.QuarterDouble, mid4.Value);
        if (mid6 >= (decimal)ChartIdentityRules.WidthConfinedShare)
            return Geometry(IdentityChipKind.Width, IdentityClaimKeys.HalfDouble, mid6.Value);

        return folder.TryGetValue(PiuCenterMetrics.PadShareMid6, out var baseline)
               && baseline.AnalyzedCharts > 0 && mid6 <= baseline.CoreCutoff
            ? Geometry(IdentityChipKind.Width, IdentityClaimKeys.Wide, mid6.Value)
            : null;
    }

    private static IdentityChipRecord? Twist(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        if (profile.GeometryOf(PiuCenterMetrics.StanceSideOn) is not { } sideOn) return null;
        var crossed = profile.GeometryOf(PiuCenterMetrics.StanceCrossed) ?? 0m;
        var isDoubles = profile.GeometryOf(PiuCenterMetrics.PadShareMid6) != null;

        if (sideOn <= (decimal)ChartIdentityRules.TwistlessShare(isDoubles)
            && crossed <= (decimal)ChartIdentityRules.TwistlessMaximumCrossed
            && IsSquareToTheScreen(profile, folder))
            return Geometry(IdentityChipKind.Twist, IdentityClaimKeys.Twistless, sideOn);

        return folder.TryGetValue(PiuCenterMetrics.StanceSideOn, out var baseline)
               && baseline.AnalyzedCharts > 0 && baseline.DrenchedCutoff > 0
               && sideOn >= baseline.DrenchedCutoff
            ? Geometry(IdentityChipKind.Twist, IdentityClaimKeys.TwistHeavy, sideOn)
            : null;
    }

    private static bool IsSquareToTheScreen(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        if (profile.GeometryOf(PiuCenterMetrics.StanceDiagonal) is not { } diagonal) return true;
        return !folder.TryGetValue(PiuCenterMetrics.StanceDiagonal, out var baseline)
               || baseline.CoreCutoff <= 0
               || diagonal <= baseline.CoreCutoff;
    }

    private static IdentityChipRecord? LongestRun(ChartBadgeProfile profile)
    {
        if (profile.GeometryOf(PiuCenterMetrics.SustainTime) is not { } seconds || seconds <= 0) return null;
        if (profile.GeometryOf(PiuCenterMetrics.ChartSpan) is not { } span || span <= 0) return null;
        return seconds / span >= (decimal)ChartIdentityRules.LongestRunShare
            ? new IdentityChipRecord(IdentityChipKind.LongestRun, IdentityTier.Identity,
                IdentityClaimKeys.LongestRun, IdentityClaimKeys.LongestRun, null, seconds)
            : null;
    }

    private static IdentityChipRecord? Holds(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        if (profile.GeometryOf(PiuCenterMetrics.HoldShare) is not { } share) return null;
        if (!folder.TryGetValue(PiuCenterMetrics.HoldShare, out var baseline)
            || baseline.PresentCount < ChartIdentityRules.MinimumHoldFolderSize) return null;

        if (baseline.DrenchedCutoff > 0 && share >= baseline.DrenchedCutoff)
            return profile.HoldsAreCredible
                ? Geometry(IdentityChipKind.Holds, IdentityClaimKeys.HoldHeavy, share)
                : null;

        return baseline.CoreCutoff > 0 && share <= baseline.CoreCutoff
            ? Geometry(IdentityChipKind.Holds, IdentityClaimKeys.FewHolds, share)
            : null;
    }

    private static IdentityChipRecord? Speed(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        if (profile.GeometryOf(PiuCenterMetrics.Nps) is not { } nps || nps <= 0) return null;
        if (!folder.TryGetValue(PiuCenterMetrics.Nps, out var baseline) || baseline.DrenchedCutoff <= 0) return null;
        if (nps >= baseline.DrenchedCutoff)
            return Geometry(IdentityChipKind.Speed, IdentityClaimKeys.VeryFast, nps);
        return nps <= baseline.CoreCutoff
            ? Geometry(IdentityChipKind.Speed, IdentityClaimKeys.VerySlow, nps)
            : null;
    }

    private static IdentityChipRecord? HardSection(ChartBadgeProfile profile, ISet<string> claimed,
        ISet<string> present)
    {
        if (profile.CruxPeakiness is not { } peakiness
            || peakiness < ChartIdentityRules.HardSectionFeaturePeakiness) return null;

        var badges = profile.CruxBadges
            .Where(b => !ChartIdentityRules.IsPadGeographyBadge(b))
            .Where(b => !ChartIdentityRules.IsBracketFamily(b) || profile.BracketsAreCredible)
            .Where(b => !claimed.Contains(b))
            .Take(ChartIdentityRules.MaxHardSectionBadges)
            .Select(b => new IdentityChipBadge(b, BadgeLabels.DisplayName(b), BadgeLabels.CategoryFor(b)))
            .ToArray();
        if (badges.Length == 0) return null;

        foreach (var badge in badges) present.Remove(badge.Badge);

        return new IdentityChipRecord(IdentityChipKind.HardSection,
            peakiness >= ChartIdentityRules.HardSectionIdentityPeakiness
                ? IdentityTier.Identity
                : IdentityTier.Feature,
            string.Empty, string.Empty, null, profile.CruxDuration, badges);
    }

    private static IEnumerable<IdentityChipRecord> PadGeographyFeatures(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        foreach (var (metric, badge) in new[]
                 {
                     (PiuCenterMetrics.PadShareMid6, "mid6_doubles"),
                     (PiuCenterMetrics.PadShareMid4, "mid4_doubles")
                 })
        {
            if (profile.GeometryOf(metric) is not { } share) continue;
            if (!folder.TryGetValue(metric, out var baseline) || baseline.DrenchedCutoff <= 0) continue;
            if (share < baseline.DrenchedCutoff) continue;
            yield return Chip(IdentityChipKind.Core, IdentityTier.Feature, badge, share);
        }
    }

    private static bool IsExtremeSustain(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder)
    {
        return profile.GeometryOf(PiuCenterMetrics.TimeUnderTension) is { } tension
               && folder.TryGetValue(PiuCenterMetrics.TimeUnderTension, out var baseline)
               && baseline.DrenchedCutoff > 0
               && tension >= baseline.DrenchedCutoff;
    }

    private static bool ClearsClaimBar(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder, string badge)
    {
        return ChartIdentityRules.IsWholeChartBadge(badge)
               || (folder.TryGetValue(badge, out var baseline)
                   && profile.CoverageOf(badge) >= baseline.ClaimCoverage);
    }

    private static decimal Margin(ChartBadgeProfile profile,
        IReadOnlyDictionary<string, ChartFolderBaseline> folder, string badge)
    {
        if (ChartIdentityRules.IsWholeChartBadge(badge)) return 0m;
        return profile.CoverageOf(badge) - (folder.TryGetValue(badge, out var baseline) ? baseline.CoreCutoff : 0m);
    }

    private static decimal? Coverage(ChartBadgeProfile profile, string badge)
    {
        return ChartIdentityRules.IsWholeChartBadge(badge) ? null : profile.CoverageOf(badge);
    }

    private static IdentityChipRecord Chip(IdentityChipKind kind, IdentityTier tier, string badge, decimal? detail)
    {
        return new IdentityChipRecord(kind, tier, badge, BadgeLabels.DisplayName(badge),
            BadgeLabels.CategoryFor(badge), detail);
    }

    private static IdentityChipRecord Geometry(IdentityChipKind kind, string label, decimal detail)
    {
        return new IdentityChipRecord(kind, IdentityTier.Identity, label, label, null, detail);
    }
}
