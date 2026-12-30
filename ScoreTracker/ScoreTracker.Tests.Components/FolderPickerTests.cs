using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderPickerTests : ComponentTestBase
{
    [Fact]
    public async Task ByDefaultTheSteppersWalkOneLevelAtATime()
    {
        (ChartTypeCategory Category, int Level)? picked = null;
        var cut = RenderComponent<FolderPicker>(p => p
            .Add(x => x.Category, ChartTypeCategory.Double)
            .Add(x => x.Level, 20)
            .Add(x => x.FolderChanged, f => picked = f));

        await cut.FindAll("button.mud-icon-button")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal((ChartTypeCategory.Double, 21), picked);
    }

    [Fact]
    [Trait("Verifies", "TIERS-003")]
    public async Task TheSteppersSkipStraightPastFoldersTheHostHasNothingFor()
    {
        (ChartTypeCategory Category, int Level)? picked = null;
        var cut = RenderComponent<FolderPicker>(p => p
            .Add(x => x.Category, ChartTypeCategory.Double)
            .Add(x => x.Level, 20)
            .Add(x => x.IsMissing, (_, l) => l is not (20 or 25))
            .Add(x => x.FolderChanged, f => picked = f));

        await cut.FindAll("button.mud-icon-button")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal((ChartTypeCategory.Double, 25), picked);
    }

    [Fact]
    [Trait("Verifies", "TIERS-003")]
    public async Task ThePanelStaysOpenWhileTheTypeIsSwitchedAndTheLevelShutsIt()
    {
        var picked = new List<(ChartTypeCategory Category, int Level)>();
        var cut = Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<FolderPicker>(1);
            builder.AddAttribute(2, nameof(FolderPicker.Category), ChartTypeCategory.Double);
            builder.AddAttribute(3, nameof(FolderPicker.Level), (int?)20);
            builder.AddAttribute(4, nameof(FolderPicker.FolderChanged), EventCallback.Factory.Create<(ChartTypeCategory, int)>(this, picked.Add));
            builder.CloseComponent();
        });
        await cut.Find(".folder-picker-anchor button").ClickAsync(new MouseEventArgs());

        await cut.FindAll(".folder-picker-types button").Single(type => type.TextContent == "Singles").ClickAsync(new MouseEventArgs());
        Assert.Empty(picked);
        Assert.Equal("true", cut.Find(".folder-picker-anchor button").GetAttribute("aria-expanded"));

        await cut.FindAll(".folder-picker-level").Single(level => level.TextContent == "18").ClickAsync(new MouseEventArgs());
        Assert.Equal([(ChartTypeCategory.Single, 18)], picked);
        Assert.Equal("false", cut.Find(".folder-picker-anchor button").GetAttribute("aria-expanded"));
        Assert.Empty(cut.FindAll(".folder-picker-level"));
    }

    [Fact]
    public void AStepperWithNoEnabledFolderLeftIsDisabled()
    {
        var cut = RenderComponent<FolderPicker>(p => p
            .Add(x => x.Category, ChartTypeCategory.Double)
            .Add(x => x.Level, 20)
            .Add(x => x.IsMissing, (_, l) => l != 20));

        var arrows = cut.FindAll("button.mud-icon-button");
        Assert.True(arrows[0].HasAttribute("disabled"));
        Assert.True(arrows[1].HasAttribute("disabled"));
    }

    [Fact]
    public void TheLabelNamesTheFolderInView()
    {
        var cut = RenderComponent<FolderPicker>(p => p
            .Add(x => x.Category, ChartTypeCategory.Single)
            .Add(x => x.Level, 18));

        Assert.Contains("S18", cut.Markup);
    }

    [Fact]
    public void TheLabelWearsTheMixesOwnShorthand()
    {
        var cut = RenderComponent<FolderPicker>(p => p
            .Add(x => x.Category, ChartTypeCategory.Double)
            .Add(x => x.Mix, MixEnum.Rise)
            .Add(x => x.Level, 18));

        Assert.Contains("HD18", cut.Markup);
    }
}
