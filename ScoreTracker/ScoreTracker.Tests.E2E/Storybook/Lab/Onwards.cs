using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Onwards : ComponentBase, IDisposable
{
    private readonly Dictionary<string, string> _texts = new() { ["comment"] = "", ["answer"] = "" };

    private ElementReference _inside;
    private Timer? _timer;
    private int _ticks;
    private string _went = "";

    [Inject]
    private IJSRuntime Browser { get; set; } = null!;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("b id=ticks", Draw.Words(_ticks)));
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Odin D23"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Odin D23"), ("Closes", CloseRule.AskFirst), ("Ask", "Discard this comment?"),
            ("ChildContent", Draw.All(Went, Draw.Html("""<a id="player" href="/Lab/Rows">PLAYERTWO</a> <a id="beside" href="/Lab/Rows" target="_blank">Beside</a> <a id="file" href="data:text/plain,x" download="x.txt">File</a> <a id="here" href="#">Here</a>"""), Draw.Part<Tabs>(("Label", "Odin D23"), ("Items", new[] { new TabItem("Comments", "comments"), new TabItem("Steps", "steps") }), ("ChildContent", (RenderFragment<string>)Inside)))),
            ("Foot", Draw.All(Leads("next", "", () => _went += "next. "), Leads("cancel", ".answers", () => _went += "cancel. "), Draw.Part<Button>(("id", "thread"), ("OnClick", EventCallback.Factory.Create(this, GoToTheThreadAsync)), ("ChildContent", Draw.Words("Another thread")))))));
    }

    private void Went(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "id", "went");
        builder.AddElementReferenceCapture(2, inside => _inside = inside);
        builder.AddContent(3, _went);
        builder.CloseElement();
    }

    private RenderFragment Inside(string tab) => tab == "steps" ? Draw.Words("The steps") : Draw.All(Typing("comment"), Draw.Box("div class=answers", Typing("answer")));

    private RenderFragment Typing(string name) => Draw.Part<TextField>(("Label", name), ("id", name), ("Lines", 2), ("Value", _texts[name]), ("ValueChanged", EventCallback.Factory.Create<string>(this, text => _texts[name] = text)));

    private RenderFragment Leads(string id, string within, Action where) => Draw.Part<Button>(("id", id), ("data-leaves", within), ("OnClick", EventCallback.Factory.Create(this, where)), ("ChildContent", Draw.Words(id)));

    private async Task GoToTheThreadAsync()
    {
        if (!await Browser.InvokeAsync<bool>("PIU.stays", _inside, ".answers")) _went += "thread. ";
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
