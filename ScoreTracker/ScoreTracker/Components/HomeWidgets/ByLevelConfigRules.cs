using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public static class ByLevelConfigRules
{
    public static IReadOnlyList<BreakdownMetric> MetricsFor(MixEnum? mix) =>
        mix is { } m && m.UsesLegacyScoring()
            ? new[] { BreakdownMetric.LetterGrade, BreakdownMetric.Pass, BreakdownMetric.ChartAge }
            : new[]
            {
                BreakdownMetric.Score, BreakdownMetric.LetterGrade, BreakdownMetric.Plate, BreakdownMetric.Pass,
                BreakdownMetric.ChartAge
            };

    public static string TitleKey(BreakdownMetric metric, BreakdownAggregation aggregation) => (metric, aggregation) switch
    {
        (BreakdownMetric.Score, BreakdownAggregation.Distribution) => "Score Distribution",
        (BreakdownMetric.Score, BreakdownAggregation.Completion) => "Score Completion",
        (BreakdownMetric.LetterGrade, BreakdownAggregation.Breakdown) => "Grade Distribution",
        (BreakdownMetric.LetterGrade, BreakdownAggregation.Completion) => "Grade Completion",
        (BreakdownMetric.LetterGrade, BreakdownAggregation.Distribution) => "Average Grade by Level",
        (BreakdownMetric.Plate, BreakdownAggregation.Breakdown) => "Plate Distribution",
        (BreakdownMetric.Plate, BreakdownAggregation.Completion) => "Plate Completion",
        (BreakdownMetric.Plate, BreakdownAggregation.Distribution) => "Average Plate by Level",
        (BreakdownMetric.Pass, BreakdownAggregation.Breakdown) => "Pass Breakdown",
        (BreakdownMetric.Pass, BreakdownAggregation.Completion) => "Clear Progress",
        (BreakdownMetric.ChartAge, _) => "Chart Age by Level",
        _ => "By-Level Breakdown"
    };

    public static IReadOnlyList<BreakdownAggregation> AggregationsFor(BreakdownMetric metric) => metric switch
    {
        BreakdownMetric.Score => new[] { BreakdownAggregation.Distribution, BreakdownAggregation.Completion },
        BreakdownMetric.Pass => new[] { BreakdownAggregation.Breakdown, BreakdownAggregation.Completion },
        BreakdownMetric.ChartAge => new[] { BreakdownAggregation.Distribution, BreakdownAggregation.Completion },
        _ => new[]
        {
            BreakdownAggregation.Distribution, BreakdownAggregation.Breakdown, BreakdownAggregation.Completion
        }
    };
}
