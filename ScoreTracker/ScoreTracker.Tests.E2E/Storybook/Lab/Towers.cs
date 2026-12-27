using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Towers : ComponentBase, IDisposable
{
    private Timer? _timer;
    private int _ticks;
    private int _saved = SampleSessions.AllAtOnce.NewIn(0);
    private int _at;
    private string _pressed = "nothing";

    [Parameter]
    public SampleSessions Sessions { get; set; } = SampleSessions.Forty;

    [Parameter]
    public bool IsLive { get; set; }

    protected override void OnInitialized() => _at = Sessions.Last;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && IsLive) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (IsLive)
        {
            builder.AddContent(0, Draw.Box("div style=height:5rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Holds("at", _at), Holds("pressed", _pressed))));
            builder.AddContent(1, Press("read", "Read again", () => _saved = 0));
            builder.AddContent(2, Press("save", "Save ten", () => _saved += 10));
        }

        builder.AddContent(3, Draw.Part<Skyline>([
            ("id", "sky"), ("Streets", Sessions.WithOnly(_saved, Sessions.Last)), ("Mix", MixEnum.Phoenix2), ("Label", "Charts passed, folder by folder"), ("At", _at), ("Live", true), .. IsLive ? new (string, object?)[] { ("OnPick", EventCallback.Factory.Create<FolderTower>(this, tower => _pressed = tower.Name)) } : []
        ]));
    }

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id}-holds style=margin:0", Draw.Words(holds));

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
