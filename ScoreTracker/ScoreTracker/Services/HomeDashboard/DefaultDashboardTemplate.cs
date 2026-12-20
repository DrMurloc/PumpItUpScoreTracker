using ScoreTracker.Web.Components.HomeWidgets;

namespace ScoreTracker.Web.Services.HomeDashboard;

public static class DefaultDashboardTemplate
{
    public sealed record Entry(string TypeId, string SizeToken, string ConfigJson);

    public static IReadOnlyList<Entry> Entries { get; } = Build();

    private static IReadOnlyList<Entry> Build()
    {
        return new[]
        {
            new Entry("pumbility", "1x2", "{}"),
            new Entry("suggested-charts", "1x2",
                WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.PumbilityPush })),
            new Entry("import-scores", "1x1", "{}"),
            new Entry("daily-step", "1x2", "{}"),
            new Entry("community-highlights", "1x3", "{}"),
            new Entry("by-level-breakdown", "2x2",
                WidgetConfigJson.Write(new ByLevelBreakdownConfig
                {
                    Metric = BreakdownMetric.Pass,
                    Aggregation = BreakdownAggregation.Breakdown,
                    SeparateSinglesDoubles = false,
                    MinLevel = 1,
                    MaxLevel = 29
                })),
            new Entry("weekly-challenge", "1x2", "{}"),
            new Entry("suggested-charts", "4x1",
                WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.TitleHunt }))
        };
    }
}
