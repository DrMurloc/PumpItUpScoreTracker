using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Draws : LabPart
{
    private int _pressed;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p style=height:2rem;margin:0;overflow:hidden", Draw.All(Drawn, Draw.Html(" "), Draw.Box("b id=pressed", Draw.Words(_pressed)))));
        builder.AddContent(6, List("whole", 300, Card(2, ("Chart", SampleDraw.Paradoxx), ("Fate", ChartFate.Vetoed), ("OnPress", EventCallback.Factory.Create(this, () => _pressed++))),
            Card(3, ("Chart", SampleDraw.GoodNight), ("Density", UiDensity.Table), ("Fate", ChartFate.Protected), ("OnPress", EventCallback.Factory.Create(this, () => _pressed++)))));
        foreach (var mix in Palettes.ThemedMixes)
            builder.AddContent(9, Draw.Box($"div class=on-white data-mix={Palettes.SlugFor(mix)}", List($"white-{Palettes.SlugFor(mix)}", 150, Card(6, ("Chart", SampleDraw.MilK), ("Mix", mix)), Card(7, ("Chart", SampleDraw.MilK), ("Mix", mix), ("Fate", ChartFate.Vetoed)), Card(8, ("Chart", SampleCharts.LongestName), ("Mix", mix)))));
    }

    private static RenderFragment List(string id, int wide, params RenderFragment[] cards) => Draw.Box($"ol id={id} style=display:grid;gap:10px;margin:0;padding:0;grid-template-columns:repeat(auto-fill,{wide}px)", Draw.All(cards));

    private static RenderFragment Card(object key, params (string Setting, object? Value)[] settings) => builder =>
    {
        builder.OpenComponent<DrawnChart>(0);
        builder.SetKey(key);
        foreach (var (setting, value) in settings.Any(each => each.Setting == "Mix") ? settings : [.. settings, ("Mix", MixEnum.Phoenix2)]) builder.AddComponentParameter(1, setting, value);
        builder.CloseComponent();
    };
}
