namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartStepChartRecord(
    string Vintage,
    DateTimeOffset BankedAt,
    int Panels,
    bool BeatsAligned,
    StepChartVisibility Visibility,
    int? NoteCount,
    int ImpliedTotal,
    IReadOnlyList<StepChartRowRecord> Rows,
    IReadOnlyList<StepChartHoldRecord> Holds,
    IReadOnlyList<decimal> TickTimes,
    IReadOnlyList<StepChartSegmentRecord> Segments,
    IReadOnlyList<StepChartRangeRecord> RangesOfInterest,
    int? Meter = null)
{
    public bool HasMarkers => Visibility.HasMarkers(NoteCount);
}

[ExcludeFromCodeCoverage]
public sealed record StepChartRowRecord(decimal Time, int PanelMask, int LeftFootMask, int Quant, decimal? Beat);

[ExcludeFromCodeCoverage]
public sealed record StepChartHoldRecord(int Panel, decimal Start, decimal End, bool IsLeftFoot);

[ExcludeFromCodeCoverage]
public sealed record StepChartSegmentRecord(
    decimal Start,
    decimal End,
    decimal? Enps,
    IReadOnlyList<string>? Badges = null,
    decimal? Level = null,
    string? Pace = null);

[ExcludeFromCodeCoverage]
public sealed record StepChartRangeRecord(decimal Start, decimal End);
