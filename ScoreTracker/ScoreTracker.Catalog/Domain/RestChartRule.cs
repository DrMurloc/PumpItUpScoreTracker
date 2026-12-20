namespace ScoreTracker.Catalog.Domain;

internal sealed record RestChartMeasures(
    double StepsPerSecond,
    int StepsPercentile,
    double HoldShare,
    int HoldPercentile,
    double HardTwistShare,
    double CruxDensity,
    int CruxPercentile,
    bool HasDrillOrAnchorRun);

internal static class RestChartRule
{
    public const int MaxStepsPercentile = 25;

    public const int MinHoldPercentile = 75;

    public const double MaxHardTwistShare = 0.50;

    public const int MaxCruxPercentile = 60;

    public static bool IsRest(RestChartMeasures m) =>
        m.StepsPercentile <= MaxStepsPercentile &&
        m.HoldPercentile >= MinHoldPercentile &&
        !m.HasDrillOrAnchorRun &&
        m.HardTwistShare <= MaxHardTwistShare &&
        m.CruxPercentile <= MaxCruxPercentile;

    public static int Percentile(IReadOnlyCollection<double> folder, double value) =>
        folder.Count == 0 ? 0 : (int)Math.Round(100.0 * folder.Count(v => v < value) / folder.Count);
}
