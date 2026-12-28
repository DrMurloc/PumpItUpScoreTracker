using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Settles : ComponentBase, IDisposable
{
    private readonly List<string> _here = ["Odin", "Altale", "MilK", "See"];
    private readonly List<string> _elsewhere = ["Odin", "Altale", "MilK", "See"];

    private Timer? _timer;
    private int _ticks;
    private int _more;
    private int _beside;
    private int _begun;
    private int _saved;
    private bool _isOver;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p id=told style=height:2rem;margin:0;overflow:hidden", Draw.All(Told("ticks", _ticks), Told("more", _more), Told("beside", _beside), Told("begun", _begun), Told("saved", _saved))));
        builder.AddContent(1, Draw.Box("div data-settles", Draw.All(
            Rows("here", _here),
            Draw.Box("div style=display:flex", Draw.All(Small("plus", "+", () => _more++), Small("next", "→", () => _beside++))),
            Draw.Part<Button>(("id", "ask"), ("Opens", "sure"), ("ChildContent", Draw.Words("New match"))),
            Draw.Part<Dialog>(("Id", "sure"), ("Title", "New match"), ("ChildContent", Press("begin", "Quarterfinals", () => _begun++))),
            Draw.Part<Dock>(("data-inline", ""), ("Main", _isOver ? Press("fresh", "Another match", () => _saved++) : Draw.Box("div", Press("done", "Done", () => _isOver = true)))))));
        builder.AddContent(2, Rows("elsewhere", _elsewhere));
    }

    private static RenderFragment Told(string id, object what) => Draw.Box($"b id={id} style=margin-right:1rem", Draw.Words(what));

    private RenderFragment Rows(string id, List<string> rows) => Draw.Box($"div id={id} style=display:grid;height:12rem;align-content:start", Draw.All(rows.Select(row => Keyed(row, Press($"{id}-{row}", $"Take {row} out", () => rows.Remove(row)))).ToArray()));

    private static RenderFragment Keyed(string key, RenderFragment inside) => builder =>
    {
        builder.OpenElement(0, "div");
        builder.SetKey(key);
        builder.AddAttribute(1, "style", "height:2.75rem");
        builder.AddContent(2, inside);
        builder.CloseElement();
    };

    private RenderFragment Small(string id, string words, Action press) => builder =>
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "id", id);
        builder.AddAttribute(2, "style", "width:30px;height:44px;padding:0");
        builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, press));
        builder.AddContent(4, words);
        builder.CloseElement();
    };

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
