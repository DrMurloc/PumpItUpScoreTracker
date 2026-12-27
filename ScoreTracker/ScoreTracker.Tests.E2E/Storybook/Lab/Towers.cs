using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Towers : ComponentBase, IDisposable
{
    private readonly List<int> _heard = [];

    private Timer? _timer;
    private int _ticks;
    private int _saved = SampleSessions.AllAtOnce.NewIn(0);
    private int _at;
    private bool _isIn = true;
    private string _pressed = "nothing";

    [Parameter]
    public SampleSessions Sessions { get; set; } = SampleSessions.Forty;

    [Parameter]
    public bool IsLive { get; set; }

    [Parameter]
    public int? OpensOn { get; set; }

    private IReadOnlyList<SessionBar> Bars => _isIn ? Sessions.Bars : Sessions.Bars.SkipLast(1).ToArray();

    protected override void OnInitialized() => _at = OpensOn ?? Sessions.Last;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && IsLive) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (IsLive)
        {
            builder.AddContent(0, Draw.Box("div style=height:5rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Holds("at", _at), Holds("pressed", _pressed), Holds("heard", string.Join(' ', _heard)))));
            builder.AddContent(1, Press("read", "Read again", () => _saved = 0));
            builder.AddContent(2, Press("save", "Save ten", Save));
            builder.AddContent(3, Press("fifth", "Go to the fifth", () => _at = 4));
            builder.AddContent(4, Press("before", "Before the last came in", () => (_saved, _isIn, _at) = (0, false, 20)));
        }

        builder.AddContent(5, Draw.Part<Skyline>([
            ("id", "sky"), ("Streets", Sessions.WithOnly(_saved, Sessions.Last)), ("Mix", MixEnum.Phoenix2), ("Label", "Charts passed, folder by folder"), ("At", _at), ("Live", true), .. IsLive ? new (string, object?)[] { ("OnPick", EventCallback.Factory.Create<FolderTower>(this, tower => _pressed = tower.Name)) } : []
        ]));
        builder.AddContent(6, Draw.Part<SessionStrip>([
            ("id", "strip"), ("Moves", "sky"), ("Bars", Bars), ("Value", _at), ("Next", !_isIn || _saved >= Sessions.NewIn(Sessions.Last)), ("Label", "Which session is shown"), ("Note", "Press or drag to go back"), .. IsLive ? new (string, object?)[] { ("ValueChanged", EventCallback.Factory.Create<int>(this, Hear)) } : []
        ]));
        if (!IsLive) builder.AddContent(7, Draw.Box("div style=height:100rem", Draw.Words("Far down")));
    }

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id}-holds style=margin:0", Draw.Words(holds));

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));

    private void Save() => (_saved, _isIn, _at) = (_saved + 10, true, Sessions.Last);

    private void Hear(int at)
    {
        _heard.Add(at);
        _at = at;
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
