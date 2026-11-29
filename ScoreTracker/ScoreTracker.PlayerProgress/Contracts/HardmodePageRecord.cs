using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodePageRecord(
    MixEnum Mix,
    ChartType? Pool_,
    HardmodePoolTotals Combined,
    HardmodePoolTotals Singles,
    HardmodePoolTotals Doubles,
    IReadOnlyList<PoolEntry> Pool,
    IReadOnlyList<PoolEntry> ScoredOutsidePool,
    IReadOnlyList<TitleRail> Rails,
    int QualifyingCharts);

[ExcludeFromCodeCoverage]
public sealed record HardmodePoolTotals(double Total, int Held, int? Rank, int? Field)
{
    public static HardmodePoolTotals Empty { get; } = new(0, 0, null, null);
}
