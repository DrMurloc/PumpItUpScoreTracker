using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Draws : ComponentBase, IDisposable
{
    private static readonly Chart[] Cards = [SampleDraw.IoliteSky, SampleDraw.GoodNight, SampleDraw.Chimera];

    private Timer? _timer;
    private int _ticks;
    private int _deal;
    private int _pressed;
    private Chart? _asked;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p style=height:2rem;margin:0;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Html(" "), Draw.Box("b id=pressed", Draw.Words(_pressed)))));
        builder.AddContent(1, Draw.Part<Button>(("id", "deal"), ("OnClick", EventCallback.Factory.Create(this, () => _deal++)), ("ChildContent", Draw.Words("Deal"))));
        builder.AddContent(2, List("dealt", 140, Cards.Select((card, at) => Card((card, _deal), ("Chart", card), ("Turns", _deal > 0 ? at : null))).ToArray()));
        builder.AddContent(3, List("rows", 300, Cards.Select((card, at) => Card((card, _deal), ("Chart", card), ("Density", UiDensity.Table), ("Number", at + 1), ("Turns", _deal > 0 ? at : null))).ToArray()));
        builder.AddContent(4, List("asked", 140, Card(1, ("Chart", SampleDraw.IoliteSky), ("Opens", "its-box"), ("OnMenu", EventCallback.Factory.Create(this, () => _asked = SampleDraw.IoliteSky)))));
        if (_asked != null) builder.AddContent(5, Draw.Part<Popover>(("id", "its-box"), ("Label", "Change Iolite Sky"), ("ChildContent", Draw.Words("Swap, keep or take out"))));
        builder.AddContent(6, List("whole", 300, Card(2, ("Chart", SampleDraw.Paradoxx), ("Fate", ChartFate.Vetoed), ("OnPress", EventCallback.Factory.Create(this, () => _pressed++))),
            Card(3, ("Chart", SampleDraw.GoodNight), ("Density", UiDensity.Table), ("Fate", ChartFate.Protected), ("OnPress", EventCallback.Factory.Create(this, () => _pressed++)))));
        builder.AddContent(7, List("narrow", 75, Card(4, ("Chart", SampleDraw.GoodNight), ("Fate", ChartFate.Protected))));
        builder.AddContent(8, List("narrow-no-more", 76, Card(5, ("Chart", SampleDraw.GoodNight), ("Fate", ChartFate.Protected))));
        builder.AddContent(10, List("long", 260, Card(9, ("Chart", SampleCharts.LongestName), ("Density", UiDensity.Table), ("Number", 1), ("Opens", "nothing"))));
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

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
