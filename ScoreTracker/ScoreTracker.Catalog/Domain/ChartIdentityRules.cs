namespace ScoreTracker.Catalog.Domain;

internal static class ChartIdentityRules
{
    public const double PresenceBudget = 0.10;

    public const decimal FallbackQualifyingCoverage = 0.30m;

    private static readonly IReadOnlySet<string> WholeChartBadges =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bursty", "sustained",
            "twists", "run_without_twists"
        };

    private static readonly IReadOnlySet<string> BracketFamilyBadges =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bracket", "bracket_run", "bracket_drill", "bracket_jump", "bracket_twist", "staggered_bracket"
        };

    private static readonly IReadOnlySet<string> LimbPredictedBadges =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "footswitch", "hold_footswitch", "hold_footslide" };

    public const double MinimumRepeatedPanelShare = 0.05;

    public const double LongestRunShare = 0.22;

    public const double CoreQuantile = 0.75;

    public const double DrenchedQuantile = 0.90;

    public const decimal CoreCoverageFloor = 0.15m;

    public const double UniquePrevalence = 0.12;

    public const decimal ClaimMarginMultiple = 1.25m;

    public const decimal SpikePeakiness = 0.7m;

    public const decimal HardSectionIdentityPeakiness = 0.5m;

    public const decimal HardSectionFeaturePeakiness = 0.25m;

    public const double WidthConfinedShare = 0.995;

    public const double WideQuantile = 0.10;

    public const double PadShareFeatureQuantile = 0.75;

    public const double TwistlessShareSingles = 0.05;

    public const double TwistlessShareDoubles = 0.10;

    public const double TwistlessMaximumCrossed = 0.02;

    public const double TwistlessDiagonalQuantile = 0.10;

    public const double TwistHeavyQuantile = 0.90;

    public const double MinimumBracketRowShare = 0.03;

    public const double SpeedIdentityZ = 1.5;

    public const double HoldHeavyQuantile = 0.90;

    public const double FewHoldsQuantile = 0.10;

    public const int MinimumHoldFolderSize = 15;

    public const decimal HoldTrustMultiple = 1.5m;

    public const int MaxUniqueChips = 2;
    public const int MaxCoreChips = 3;

    public const int MaxHardSectionBadges = 2;

    public const int MaxFallbackChips = 3;

    public static double AllowedShare(double prevalence)
    {
        return prevalence <= 0 ? 0 : Math.Min(prevalence, PresenceBudget / prevalence);
    }

    public static bool IsWholeChartBadge(string badge)
    {
        return WholeChartBadges.Contains(badge);
    }

    public static bool IsBracketFamily(string badge)
    {
        return BracketFamilyBadges.Contains(badge);
    }

    public static bool IsLimbPredicted(string badge)
    {
        return LimbPredictedBadges.Contains(badge);
    }

    public static bool IsPadGeographyBadge(string badge)
    {
        return GeographyBadges.Contains(badge);
    }

    private static readonly IReadOnlySet<string> GeographyBadges =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "mid4_doubles", "mid6_doubles", "side3_singles" };

    public static double TwistlessShare(bool isDoubles)
    {
        return isDoubles ? TwistlessShareDoubles : TwistlessShareSingles;
    }
}
