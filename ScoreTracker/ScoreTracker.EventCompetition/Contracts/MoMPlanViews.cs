using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

public enum MoMEnergy
{
    Good,

    Great,

    TopOfMyGame
}

public enum MoMPush
{
    Steady,

    Push,

    AllOut
}

[ExcludeFromCodeCoverage]
public sealed record MoMPlanChartView(
    Chart Chart,
    PhoenixScore Score,
    PhoenixPlate? Plate,
    bool IsProjected,
    int Points,
    double PointsPerSecond,
    double BalancedLevel,
    bool InSet,
    bool IsClosing,
    RestChartFacts? Rest)
{
    public bool IsFinisher => Chart.Song.Duration >= TimeSpan.FromMinutes(3);
}

[ExcludeFromCodeCoverage]
public sealed record MoMPlanView(
    Guid BoardId,
    string SeasonName,
    MixEnum Mix,
    ChartType ChartType,
    TimeSpan Window,
    TimeSpan RestPerChart,
    MoMEnergy Energy,
    MoMPush Push,
    int? LevelCap,
    double? Anchor,
    int ProjectedPoints,
    int ChartsPlanned,
    double AverageBalancedLevel,
    PhoenixScore AverageScore,
    TimeSpan Downtime,
    int? BankedThisSeason,
    IReadOnlyList<MoMPlanChartView> Charts);
