using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Picks : ComponentBase, IDisposable
{
    private static readonly Choice<string>[] Rules = [new("off", "Nothing glows"), new("percent", "Top {0} %"), new("places", "Top {0} places")];

    private readonly Dictionary<string, int?> _numbers = new() { ["percent"] = 10, ["places"] = 3 };

    private HashSet<SignInWay> _connected = [SignInWay.Discord, SignInWay.Google];
    private Timer? _timer;
    private int _ticks;
    private string? _plate = "Fair Game";
    private string _rule = "off";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=plate-holds", Draw.Words(_plate ?? "none")),
            Draw.Box("p id=rule-holds", Draw.Words($"{_rule}, {_numbers["percent"]} %, {_numbers["places"]} places")))));
        builder.AddContent(1, Draw.Box("div id=plates style=padding:.5rem", Draw.Part<PicturePick>(("Label", "Plate"), ("Art", ArtKind.Plate), ("Mix", (MixEnum?)MixEnum.Phoenix2), ("Value", _plate),
            ("IsOff", (string plate) => plate == "Extreme Game"), ("ValueChanged", EventCallback.Factory.Create<string?>(this, plate => _plate = plate)))));
        builder.AddContent(2, Draw.Box("div id=rules style=padding:.5rem", Draw.Part<RadioList<string>>(("Label", "Glow"), ("Items", Rules), ("Value", _rule), ("ValueChanged", EventCallback.Factory.Create<string>(this, rule => _rule = rule)),
            ("Box", (RenderFragment<string>)Box))));
        builder.AddContent(3, Draw.Box("div id=ways style=padding:.5rem", Draw.Part<SignInChoices>(("ReturnTo", "/Account"), ("Connected", _connected), ("PiuGameOpens", "piugame"),
            ("OnDisconnect", EventCallback.Factory.Create<SignInWay>(this, way => _connected = [.. _connected.Where(other => other != way)])))));
        builder.AddContent(4, Draw.Box("div id=doors style=padding:.5rem", Draw.Part<SignInChoices>(("ReturnTo", "/Lab/Rows"))));
    }

    private RenderFragment Box(string rule) => Draw.Part<NumberField<int>>(("Label", rule), ("Inline", true), ("Min", (int?)1), ("Max", (int?)50), ("Value", _numbers.GetValueOrDefault(rule)), ("ValueChanged", EventCallback.Factory.Create<int?>(this, number => _numbers[rule] = number)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
