using System;
using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CompetitiveLevelConfigPanelTests : ComponentTestBase
{
    private CompetitiveLevelConfig? _saved;

    private IRenderedComponent<CompetitiveLevelConfigPanel> RenderPanel(string configJson, MixEnum? effective)
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "competitive-level", null, 0, "2x2", configJson, 1);
        RenderFragment panel = b =>
        {
            b.OpenComponent<CompetitiveLevelConfigPanel>(0);
            b.AddAttribute(1, nameof(CompetitiveLevelConfigPanel.Widget), widget);
            b.AddAttribute(2, nameof(CompetitiveLevelConfigPanel.OnSave),
                EventCallback.Factory.Create<(string ConfigJson, int ConfigVersion)>(this,
                    saved => _saved = WidgetConfigJson.Read<CompetitiveLevelConfig>(saved.ConfigJson)));
            b.CloseComponent();
        };
        return base.Render(builder =>
        {
            builder.OpenComponent<CascadingValue<MixEnum?>>(0);
            builder.AddAttribute(1, "Name", "EffectiveMix");
            builder.AddAttribute(2, "Value", effective);
            builder.AddAttribute(3, "ChildContent", panel);
            builder.CloseComponent();
        }).FindComponent<CompetitiveLevelConfigPanel>();
    }

    private static IRenderedComponent<MudCheckBox<bool>>[] MixBoxes(
        IRenderedComponent<CompetitiveLevelConfigPanel> cut)
    {
        return cut.FindComponents<MudCheckBox<bool>>()
            .Where(b => b.Instance.Label is not ("Singles" or "Doubles")).ToArray();
    }

    private static string?[] Checked(IRenderedComponent<CompetitiveLevelConfigPanel> cut)
    {
        return MixBoxes(cut).Where(b => b.Instance.Value).Select(b => b.Instance.Label).ToArray();
    }

    private static Task Tick(IRenderedComponent<CompetitiveLevelConfigPanel> cut, string mix, bool ticked)
    {
        var box = MixBoxes(cut).Single(b => b.Instance.Label == mix);
        return cut.InvokeAsync(() => box.Instance.ValueChanged.InvokeAsync(ticked));
    }

    private static Task Save(IRenderedComponent<CompetitiveLevelConfigPanel> cut)
    {
        return cut.InvokeAsync(() => cut.FindComponents<MudButton>().Last().Instance.OnClick.InvokeAsync());
    }

    [Fact]
    [Trait("Verifies", "PROGWID-002")]
    [Trait("Verifies", "PROGWID-011")]
    public void EachMixTheWidgetDrawsHasABox()
    {
        var cut = RenderPanel("{}", MixEnum.Phoenix);

        Assert.Equal(new[] { "Phoenix", "Phoenix 2", "Rise", "Rise Arcade" },
            MixBoxes(cut).Select(b => b.Instance.Label));
    }

    [Theory]
    [InlineData(MixEnum.Rise, "Rise")]
    [InlineData(MixEnum.RiseArcade, "Rise Arcade")]
    [Trait("Verifies", "PROGWID-011")]
    public void SettingsOpenedOnARisePageTickThatMixAlone(MixEnum page, string ticked)
    {
        Assert.Equal(new[] { ticked }, Checked(RenderPanel("{}", page)));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-011")]
    public async Task SavingKeepsEveryTickedMixAndNoneMeansFollowThePage()
    {
        var cut = RenderPanel("{\"mixes\":[\"Phoenix2\",\"Rise\"]}", MixEnum.Phoenix);
        Assert.Equal(new[] { "Phoenix 2", "Rise" }, Checked(cut));

        await Tick(cut, "Rise Arcade", true);
        await Tick(cut, "Phoenix 2", false);
        await Save(cut);
        Assert.Equal(new[] { MixEnum.Rise, MixEnum.RiseArcade }, _saved!.Mixes);

        await Tick(cut, "Rise", false);
        await Tick(cut, "Rise Arcade", false);
        await Save(cut);
        Assert.Null(_saved!.Mixes);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-011")]
    public void AFollowCurrentConfigShowsTheMixTheWidgetIsActuallyDrawing()
    {
        var cut = RenderPanel("{}", MixEnum.Phoenix2);

        Assert.Equal(new[] { "Phoenix 2" }, Checked(cut));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-011")]
    public void AFollowCurrentConfigOnALegacyMixFallsToPhoenixLikeTheWidgetDoes()
    {
        var cut = RenderPanel("{}", MixEnum.XX);

        Assert.Equal(new[] { "Phoenix" }, Checked(cut));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-011")]
    public void AnExplicitMixListStillWinsOverTheCascade()
    {
        var cut = RenderPanel("{\"mixes\":[\"Phoenix\"]}", MixEnum.Phoenix2);

        Assert.Equal(new[] { "Phoenix" }, Checked(cut));
    }
}
