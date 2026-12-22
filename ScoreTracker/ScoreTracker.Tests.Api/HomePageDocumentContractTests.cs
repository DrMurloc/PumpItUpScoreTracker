using System.IO;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;

namespace ScoreTracker.Tests.Api;

public sealed class HomePageDocumentContractTests
{
    private static HomePageRecord SamplePage()
    {
        return new HomePageRecord(Guid.Empty, "Session Day", 0, true, SharedKernel.Enums.MixEnum.Phoenix2,
            new[]
            {
                new HomePageWidgetRecord(Guid.Empty, "pumbility", "Doubles push", 0, "1x2",
                    "{\"mix\":\"Phoenix2\",\"matchDimension\":\"Double\"}", 1),
                new HomePageWidgetRecord(Guid.Empty, "weekly-challenge", null, 1, "1x1", "{}", 1),
                new HomePageWidgetRecord(Guid.Empty, "by-level-breakdown", "PG chase", 2, "2x2",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Mix = SharedKernel.Enums.MixEnum.Phoenix2,
                        Metric = BreakdownMetric.Score,
                        Aggregation = BreakdownAggregation.Completion,
                        SeparateSinglesDoubles = true,
                        MinLevel = 20,
                        MaxLevel = 24,
                        Thresholds = new List<CompletionThreshold>
                        {
                            new() { Kind = ThresholdKind.Score, Value = "990000" },
                            new() { Kind = ThresholdKind.Score, Value = "1000000" }
                        }
                    }), 1)
            });
    }

    [Fact]
    [Trait("Verifies", "HOME-016")]
    public void ExportDocumentWireShapeIsPinned()
    {
        AssertMatchesGolden("page-export.json", PageExportService.Export(SamplePage()));
    }

    [Fact]
    [Trait("Verifies", "HOME-009")]
    [Trait("Verifies", "HOME-018")]
    public void CapabilitySchemaIsPinned()
    {
        AssertMatchesGolden("capability-schema.json", CapabilitySchemaService.Build());
    }

    private static void AssertMatchesGolden(string goldenFile, string actual)
    {
        if (Environment.GetEnvironmentVariable("REGENERATE_GOLDENS") == "1")
        {
            File.WriteAllText(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Goldens", goldenFile), actual);
            return;
        }

        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Goldens", goldenFile));
        Assert.Equal(Normalize(expected), Normalize(actual));
    }

    private static string Normalize(string json)
    {
        return json.Replace("\r\n", "\n").Trim();
    }

    [Fact]
    [Trait("Verifies", "BYLEVEL-016")]
    [Trait("Verifies", "HOME-017")]
    public void ImportRoundTripsExport()
    {
        var result = PageExportService.Parse(PageExportService.Export(SamplePage()));

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Equal("Session Day", result.Name);
        Assert.Equal(SharedKernel.Enums.MixEnum.Phoenix2, result.DefaultMix);
        Assert.Equal(3, result.Widgets.Count);
        Assert.Equal("pumbility", result.Widgets[0].WidgetType);
        Assert.Equal("1x2", result.Widgets[0].SizePreset);

        Assert.Equal("by-level-breakdown", result.Widgets[2].WidgetType);
        var breakdown = WidgetConfigJson.Read<ByLevelBreakdownConfig>(result.Widgets[2].ConfigJson);
        Assert.Equal(BreakdownAggregation.Completion, breakdown.Aggregation);
        Assert.Equal(2, breakdown.Thresholds.Count);
        Assert.Equal(ThresholdKind.Score, breakdown.Thresholds[1].Kind);
        Assert.Equal("1000000", breakdown.Thresholds[1].Value);
    }

    [Fact]
    [Trait("Verifies", "HOME-016")]
    [Trait("Verifies", "HOME-017")]
    [Trait("Verifies", "SUGGEST-002")]
    public void AToDoWidgetKeepsItsGoalAndIncludePassedThroughAnExportAndAnImport()
    {
        var config = WidgetConfigJson.Write(new SuggestedChartsConfig
            { Goal = SuggestedGoal.ToDo, IncludePassed = true });
        var page = new HomePageRecord(Guid.Empty, "Session Day", 0, true, null,
            new[] { new HomePageWidgetRecord(Guid.Empty, "suggested-charts", null, 0, "4x1", config, 1) });

        var exported = PageExportService.Export(page);
        var result = PageExportService.Parse(exported);

        Assert.Contains("\"goal\": \"ToDo\"", exported);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        var widget = Assert.Single(result.Widgets);
        Assert.Equal(("suggested-charts", "4x1"), (widget.WidgetType, widget.SizePreset));
        var imported = WidgetConfigJson.Read<SuggestedChartsConfig>(widget.ConfigJson);
        Assert.Equal((SuggestedGoal.ToDo, true), (imported.Goal, imported.IncludePassed));
    }
}
