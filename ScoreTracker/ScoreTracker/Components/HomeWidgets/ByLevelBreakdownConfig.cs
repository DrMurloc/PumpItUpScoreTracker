using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public enum BreakdownMetric
{
    Score,
    LetterGrade,
    Plate,
    Pass,

    ChartAge
}

public enum BreakdownAggregation
{
    Distribution,

    Breakdown,

    Completion
}

public enum BreakdownChartScope
{
    SinglesDoubles,
    Singles,
    Doubles,
    CoOp
}

public enum SeparateDisplay
{
    Average,
    Median,
    Min,
    Max,
    RangeIqr,
    RangeMinMax,
    RangeStdDev
}

public enum DistributionSeries
{
    Min,
    P10,
    P25,
    Median,
    Average,
    P75,
    P90,
    Max,
    MinusSigma,
    PlusSigma
}

public enum BreakdownBand
{
    None,
    InterQuartile,
    MinMax,
    StdDev
}

public enum ThresholdKind
{
    Score,
    Grade,
    Plate,
    Pass,

    Age
}

public sealed record CompletionThreshold
{
    public ThresholdKind Kind { get; set; } = ThresholdKind.Pass;

    public string? Value { get; set; }
}

public sealed record ByLevelBreakdownConfig
{
    public MixEnum? Mix { get; set; }

    public BreakdownChartScope Scope { get; set; } = BreakdownChartScope.SinglesDoubles;

    public bool SeparateSinglesDoubles { get; set; } = true;

    public SeparateDisplay SeparateDisplay { get; set; } = SeparateDisplay.Median;

    public int MinLevel { get; set; } = 17;

    public int MaxLevel { get; set; } = 23;

    public int MinPlayers { get; set; } = 2;

    public int MaxPlayers { get; set; } = 5;

    public BreakdownMetric Metric { get; set; } = BreakdownMetric.Score;

    public BreakdownAggregation Aggregation { get; set; } = BreakdownAggregation.Distribution;

    public List<DistributionSeries> Series { get; set; } = new()
    {
        DistributionSeries.P25, DistributionSeries.Median, DistributionSeries.P75
    };

    public List<int> CustomPercentiles { get; set; } = new();

    public BreakdownBand Band { get; set; } = BreakdownBand.None;

    public bool Normalize { get; set; }

    public bool IncludeUnplayed { get; set; } = true;

    public List<CompletionThreshold> Thresholds { get; set; } = new();
}
