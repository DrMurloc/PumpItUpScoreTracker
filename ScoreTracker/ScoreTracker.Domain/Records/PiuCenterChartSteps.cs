namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterChartSteps(
        IReadOnlyList<StepArrow> Taps,
        IReadOnlyList<PiuCenterStepHold> Holds,
        IReadOnlyList<PiuCenterTickSpan> TickSpans,
        IReadOnlyList<PiuCenterSegmentSpan> Segments,
        IReadOnlyList<PiuCenterRangeSpan> RangesOfInterest,
        string? SscFile,
        string? StepsType,
        int? Meter);

    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterStepHold(int Panel, decimal Start, decimal End, string Limb);

    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterTickSpan(decimal Start, decimal End, int Count);

    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterSegmentSpan(
        decimal Start,
        decimal End,
        decimal? Enps,
        IReadOnlyList<string>? Badges = null,
        decimal? Level = null);

    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterRangeSpan(decimal Start, decimal End);
}
