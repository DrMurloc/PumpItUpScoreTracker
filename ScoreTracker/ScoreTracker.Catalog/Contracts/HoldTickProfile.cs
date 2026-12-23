using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HoldTickProfile(
    IReadOnlyList<HoldTickLevelStat> Levels,
    IReadOnlyList<HoldTickChartStat> MostTicks,
    IReadOnlyList<HoldTickChartStat> FewestTicksFifteenPlus,
    IReadOnlyList<HoldTickChartStat> Charts)
{
    public int ChartsMeasured => Charts.Count;
}

[ExcludeFromCodeCoverage]
public sealed record HoldTickLevelStat(int Level, int Charts, double MedianShare, double P10Share,
    double P90Share);

[ExcludeFromCodeCoverage]
public sealed record HoldTickChartStat(Guid ChartId, string SongName, ChartType Type, int Level,
    int NoteCount, int HoldTicks, double Share);
