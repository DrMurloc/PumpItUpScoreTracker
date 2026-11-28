using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ByLevelBreakdownConfigPanelTests : ComponentTestBase
{
    // ---- adaptive rules (pure) ----

    [Fact]
    [Trait("Verifies", "BYLEVEL-005")]
    public void LegacyMixesDropScoreAndPlate()
    {
        // Phoenix mixes: Score, Letter Grade, Plate, Pass, Chart Age.
        Assert.Equal(5, ByLevelConfigRules.MetricsFor(null).Count);
        Assert.Equal(5, ByLevelConfigRules.MetricsFor(MixEnum.Phoenix2).Count);
        // Legacy scoring has no 1M-normalized score and no plates, but grades, clears, and the
        // date-based Chart Age all still apply.
        Assert.Equal(new[] { BreakdownMetric.LetterGrade, BreakdownMetric.Pass, BreakdownMetric.ChartAge },
            ByLevelConfigRules.MetricsFor(MixEnum.XX));
        Assert.Equal(new[] { BreakdownMetric.LetterGrade, BreakdownMetric.Pass, BreakdownMetric.ChartAge },
            ByLevelConfigRules.MetricsFor(MixEnum.Prime2));
    }

    [Fact]
    [Trait("Verifies", "BYLEVEL-005")]
    public void MetricRestrictsAggregations()
    {
        Assert.DoesNotContain(BreakdownAggregation.Breakdown,
            ByLevelConfigRules.AggregationsFor(BreakdownMetric.Score));
        Assert.DoesNotContain(BreakdownAggregation.Distribution,
            ByLevelConfigRules.AggregationsFor(BreakdownMetric.Pass));
        Assert.Equal(3, ByLevelConfigRules.AggregationsFor(BreakdownMetric.LetterGrade).Count);
    }

    // ---- the panel end-to-end ----

    private static HomePageWidgetRecord Widget(string configJson = "") =>
        new(Guid.NewGuid(), "by-level-breakdown", null, 0, "2x2", configJson, 1);

    private IRenderedComponent<ByLevelBreakdownConfigPanel> Render(HomePageWidgetRecord widget,
        Action<(string Json, int Version)> onSave)
    {
        return RenderComponent<ByLevelBreakdownConfigPanel>(p => p
            .Add(x => x.Widget, widget)
            .Add(x => x.OnSave, EventCallback.Factory.Create<(string, int)>(this, t => onSave((t.Item1, t.Item2))))
            .Add(x => x.OnCancel, EventCallback.Empty));
    }

    // Save goes through ClickAsync: the synchronous Click() posts the event to the
    // renderer's dispatcher and returns without waiting for it, so on a busy thread pool
    // OnSave has not fired yet when the next line reads `saved`.
    [Fact]
    [Trait("Verifies", "BYLEVEL-016")]
    public async Task SaveEmitsTheDefaultConfig()
    {
        (string Json, int Version)? saved = null;
        var cut = Render(Widget(), t => saved = t);

        await cut.FindAll("button").Single(b => b.TextContent.Contains("Save")).ClickAsync(new MouseEventArgs());

        Assert.NotNull(saved);
        var config = WidgetConfigJson.Read<ByLevelBreakdownConfig>(saved!.Value.Json);
        Assert.Equal(BreakdownMetric.Score, config.Metric);
        Assert.Equal(BreakdownAggregation.Distribution, config.Aggregation);
        Assert.Equal(17, config.MinLevel);
        Assert.Equal(23, config.MaxLevel);
    }

    [Fact]
    [Trait("Verifies", "BYLEVEL-005")]
    public async Task PinningALegacyMixCoercesAScoreMetricToGrade()
    {
        var pinnedXxWithScore = WidgetConfigJson.Write(new ByLevelBreakdownConfig
        {
            Mix = MixEnum.XX,
            Metric = BreakdownMetric.Score, // not valid for a legacy mix
            Aggregation = BreakdownAggregation.Distribution
        });
        (string Json, int Version)? saved = null;
        var cut = Render(Widget(pinnedXxWithScore), t => saved = t);

        await cut.FindAll("button").Single(b => b.TextContent.Contains("Save")).ClickAsync(new MouseEventArgs());

        var config = WidgetConfigJson.Read<ByLevelBreakdownConfig>(saved!.Value.Json);
        Assert.Equal(BreakdownMetric.LetterGrade, config.Metric); // coerced on load
        Assert.Contains(config.Aggregation, ByLevelConfigRules.AggregationsFor(config.Metric));
    }
}
