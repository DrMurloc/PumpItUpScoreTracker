using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WidgetRefreshOnImportTests
{
    [Theory]
    [InlineData("weekly-challenge")]
    [InlineData("daily-step")]
    [InlineData("folder-levels")]
    [InlineData("suggested-charts")]
    [InlineData("by-level-breakdown")]
    [Trait("Verifies", "HOME-019")]
    [Trait("Verifies", "SUGGEST-024")]
    public void ScoreReadingWidgetsRefreshWhenTheImportFinishesSaving(string typeId)
    {
        Assert.True(WidgetRegistry.TryGet(typeId)!.RefreshOnScoreImport);
    }

    [Theory]
    [InlineData("competitive-level")]
    [InlineData("pumbility")]
    [InlineData("suggested-charts")]
    [Trait("Verifies", "HOME-019")]
    [Trait("Verifies", "SUGGEST-024")]
    public void AnalysisReadingWidgetsRefreshWhenRecalculatedStatsLand(string typeId)
    {
        Assert.True(WidgetRegistry.TryGet(typeId)!.RefreshOnStatsUpdate);
    }

    [Theory]
    [InlineData("competitive-level")]
    [InlineData("pumbility")]
    [Trait("Verifies", "HOME-019")]
    public void AnalysisOnlyWidgetsDoNotReloadAtImportTime(string typeId)
    {
        Assert.False(WidgetRegistry.TryGet(typeId)!.RefreshOnScoreImport);
    }

    [Theory]
    [InlineData("weekly-challenge")]
    [InlineData("daily-step")]
    [InlineData("folder-levels")]
    [InlineData("by-level-breakdown")]
    [Trait("Verifies", "HOME-019")]
    public void ScoreOnlyWidgetsDoNotAlsoReloadWhenStatsLand(string typeId)
    {
        Assert.False(WidgetRegistry.TryGet(typeId)!.RefreshOnStatsUpdate);
    }

    [Theory]
    [InlineData("import-scores")]
    [InlineData("quick-record")]
    [InlineData("community-highlights")]
    [Trait("Verifies", "COMPWID-003")]
    [Trait("Verifies", "HOME-019")]
    public void OtherWidgetsSubscribeToNeitherSignal(string typeId)
    {
        var descriptor = WidgetRegistry.TryGet(typeId)!;
        Assert.False(descriptor.RefreshOnScoreImport);
        Assert.False(descriptor.RefreshOnStatsUpdate);
    }
}
