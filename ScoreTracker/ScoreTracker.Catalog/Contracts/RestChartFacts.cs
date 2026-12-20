namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RestChartFacts(
    Guid ChartId,
    bool IsRest,
    double StepsPerSecond,
    int StepsPercentile,
    bool FewSteps,
    double HoldShare,
    int HoldPercentile,
    bool HoldHeavy,
    bool NoDrills,
    double HardTwistShare,
    bool SoftTwists,
    double CruxDensity,
    int CruxPercentile,
    bool SoftCrux);
