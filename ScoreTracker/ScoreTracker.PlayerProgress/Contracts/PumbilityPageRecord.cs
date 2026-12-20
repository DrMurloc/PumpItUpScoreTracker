using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PumbilityPageRecord(
    MixEnum Mix,
    ChartType? Pool_,
    double Total,
    double? Bar,
    Guid? BarChartId,
    IReadOnlyList<PoolEntry> Pool,
    IReadOnlyList<PoolEntry> WaitingRoom,
    IReadOnlyList<PumbilityTarget> Targets,
    PoolBreakdown? Breakdown = null,
    PoolTotals? Totals = null,
    IReadOnlyList<TitleRail>? Rails = null,
    IReadOnlyDictionary<ChartType, PeerGroup>? Peers = null,
    Energy Energy = Energy.Great)
{
    public double PoolTop => Pool.Count == 0 ? 0 : Pool[0].Value;

    public double PoolBottom => Pool.Count == 0 ? 0 : Pool[^1].Value;

    public double PoolSpread => PoolTop <= 0 ? 0 : (PoolTop - PoolBottom) / (double)PoolTop;

    public int TiedAtBar => Bar == null
        ? 0
        : Pool.Count(p => LevelWithBar(p.Value)) + WaitingRoom.Count(w => LevelWithBar(w.Value));

    private bool LevelWithBar(double value)
    {
        return Math.Abs(value - Bar!.Value) < 0.005;
    }
}

[ExcludeFromCodeCoverage]
public sealed record PoolEntry(int Place, Guid ChartId, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken,
    DateTimeOffset RecordedDate, double Value);

[ExcludeFromCodeCoverage]
public sealed record PoolBreakdown(double Level, double FromScore, double FromPlate, double PlateHeadroom)
{
    public double Total => Level + FromScore + FromPlate;

    public double PlateSpan => FromPlate + PlateHeadroom;

    public double PlateProgress => PlateSpan <= 0 ? 0 : FromPlate / PlateSpan;

    public bool PlatesCount => PlateSpan > 0;

    public double ShareOf(double part) => Total <= 0 ? 0 : part / Total;
}

[ExcludeFromCodeCoverage]
public sealed record PoolTotals(double All, double Singles, double Doubles);

[ExcludeFromCodeCoverage]
public sealed record TitleRail(
    PumbilityPool Pool,
    double Value,
    string? Held,
    int HeldThreshold,
    string? Next,
    int? NextThreshold,
    double Ask,
    double Average,
    double? Bar,
    IReadOnlyList<AskExample> Examples,
    double? ProjectedAverage)
{
    public double Progress => NextThreshold == null || NextThreshold.Value <= HeldThreshold
        ? 1
        : Math.Clamp((Value - HeldThreshold) / (double)(NextThreshold.Value - HeldThreshold), 0, 1);

    public double Gap => NextThreshold == null ? 0 : Math.Max(0, NextThreshold.Value - Value);

    public bool AtTop => Next == null;

    public bool ProjectionReaches => ProjectedAverage != null && ProjectedAverage.Value >= Ask;
}

[ExcludeFromCodeCoverage]
public sealed record AskExample(PhoenixLetterGrade Grade, DifficultyLevel Level, ChartType Type);

[ExcludeFromCodeCoverage]
public sealed record PumbilityTarget(Guid ChartId, PhoenixScore Projected, double Gain,
    PhoenixScore? Current, bool CurrentIsBroken, TierListCategory? Difficulty,
    TargetSource Source = TargetSource.Peers, PhoenixPlate? ProjectedPlate = null);

public enum TargetSource
{
    Peers,
    Phoenix1
}
