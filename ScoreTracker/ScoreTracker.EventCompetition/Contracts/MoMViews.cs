using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoMSessionChart(
    Chart Chart,
    PhoenixScore Score,
    PhoenixPlate Plate,
    bool IsBroken,
    int SessionScore,
    int BonusPoints,
    double BalancedLevel,
    DateTimeOffset? PlayedAt);

[ExcludeFromCodeCoverage]
public sealed record MoMLevers(
    int ChartsPlayed,
    double AverageBalancedLevel,
    double AverageFolderLevel,
    PhoenixScore AverageScore,
    PhoenixLetterGrade AverageGrade,
    TimeSpan Downtime,
    TimeSpan SongTime,
    int TotalScore)
{
    public int PointsPerChart => ChartsPlayed == 0 ? 0 : TotalScore / ChartsPlayed;
}

[ExcludeFromCodeCoverage]
public sealed record MoMTimedChart(MoMSessionChart Chart, TimeSpan StartsAt, TimeSpan Length, double PointsPerSecond);

[ExcludeFromCodeCoverage]
public sealed record MoMRepricingSplit(
    int OldTotal,
    int RecomputedOldTotal,
    int ChartsReRated,
    int TablesReCut,
    int RepricedTotal)
{
    public int TotalShift => RepricedTotal - OldTotal;
}

[ExcludeFromCodeCoverage]
public sealed record MoMSharedChart(
    Chart Chart,
    PhoenixScore MyScore,
    PhoenixPlate MyPlate,
    bool MyBroken,
    int MyPoints,
    PhoenixScore TheirScore,
    PhoenixPlate TheirPlate,
    bool TheirBroken,
    int TheirPoints)
{
    public int Gap => MyPoints - TheirPoints;
}
