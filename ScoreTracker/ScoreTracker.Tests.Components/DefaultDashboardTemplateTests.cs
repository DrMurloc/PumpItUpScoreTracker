using ScoreTracker.HomePage.Contracts;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DefaultDashboardTemplateTests
{
    [Fact]
    public void EveryEntryResolvesAndUsesASupportedSize()
    {
        foreach (var entry in DefaultDashboardTemplate.Entries)
        {
            var descriptor = WidgetRegistry.TryGet(entry.TypeId);
            Assert.True(descriptor != null, $"Template references unknown widget '{entry.TypeId}'.");

            var size = SizePreset.TryParse(entry.SizeToken);
            Assert.True(size != null, $"Template size '{entry.SizeToken}' for '{entry.TypeId}' is unparseable.");
            Assert.True(descriptor!.SupportedSizes.Contains(size!.Value),
                $"'{entry.TypeId}' does not support size {entry.SizeToken}.");
        }
    }

    [Fact]
    public void FitsWithinTheWidgetCap()
    {
        Assert.True(DefaultDashboardTemplate.Entries.Count <= HomePageRecord.MaxWidgetsPerPage,
            $"The default seeds {DefaultDashboardTemplate.Entries.Count} widgets, over the " +
            $"{HomePageRecord.MaxWidgetsPerPage} cap.");
    }

    [Fact]
    [Trait("Verifies", "HOME-003")]
    public void IsTheAgreedLayoutInOrder()
    {
        var expected = new[]
        {
            ("pumbility", "1x2"),
            ("suggested-charts", "1x2"),
            ("import-scores", "1x1"),
            ("daily-step", "1x2"),
            ("community-highlights", "1x3"),
            ("by-level-breakdown", "2x2"),
            ("weekly-challenge", "1x2"),
            ("suggested-charts", "4x1")
        };
        var actual = DefaultDashboardTemplate.Entries.Select(e => (e.TypeId, e.SizeToken)).ToArray();
        Assert.Equal(expected, actual);
    }

    [Fact]
    [Trait("Verifies", "HOME-003")]
    public void AFirstPageOnRiseKeepsTheWidgetsRiseRunsInTheirOrder()
    {
        var kept = DefaultDashboardTemplate.Entries
            .Where(e => WidgetRegistry.TryGet(e.TypeId)!.SupportedMixes.Contains(SharedKernel.Enums.MixEnum.Rise))
            .Select(e => e.TypeId).ToArray();

        Assert.Equal(new[]
        {
            "pumbility", "import-scores", "daily-step", "community-highlights", "by-level-breakdown", "weekly-challenge"
        }, kept);
    }

    [Fact]
    [Trait("Verifies", "HOME-003")]
    public void NoWidgetPinsAMix()
    {
        foreach (var entry in DefaultDashboardTemplate.Entries)
        {
            switch (entry.TypeId)
            {
                case "suggested-charts":
                    Assert.Null(WidgetConfigJson.Read<SuggestedChartsConfig>(entry.ConfigJson).Mix);
                    break;
                case "by-level-breakdown":
                    Assert.Null(WidgetConfigJson.Read<ByLevelBreakdownConfig>(entry.ConfigJson).Mix);
                    break;
            }
        }
    }

    [Fact]
    [Trait("Verifies", "HOME-003")]
    public void SuggestedGoalsAreTitleHuntAndPumbilityPush()
    {
        var goals = DefaultDashboardTemplate.Entries
            .Where(e => e.TypeId == "suggested-charts")
            .Select(e => WidgetConfigJson.Read<SuggestedChartsConfig>(e.ConfigJson).Goal)
            .ToArray();
        Assert.Equal(new[] { SuggestedGoal.PumbilityPush, SuggestedGoal.TitleHunt }, goals);
    }

    [Fact]
    [Trait("Verifies", "HOME-003")]
    public void FolderCompletionIsCombinedClearsAcrossEveryLevel()
    {
        var folder = DefaultDashboardTemplate.Entries.Single(e => e.TypeId == "by-level-breakdown");
        var config = WidgetConfigJson.Read<ByLevelBreakdownConfig>(folder.ConfigJson);
        Assert.Equal(BreakdownMetric.Pass, config.Metric);
        Assert.Equal(BreakdownAggregation.Breakdown, config.Aggregation);
        Assert.False(config.SeparateSinglesDoubles);
        Assert.Equal(1, config.MinLevel);
        Assert.Equal(29, config.MaxLevel);
    }
}
