using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Shelf : ComponentBase, IDisposable
{
    private static readonly string[] Names = ["odin", "altale"];
    private static int _made;

    private readonly string _born = $"{Interlocked.Increment(ref _made)}";
    private Timer? _timer;
    private int _ticks;
    private int _pressed;
    private int _filled;
    private int _done;
    private bool _loaded;
    private bool _next;
    private bool _there;
    private bool _turned;
    private string _row = "";
    private string _heard = "";
    private string _typed = "";

    [Inject]
    private NavigationManager Site { get; set; } = null!;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p id=count", Draw.Words($"made {_born}, pressed {_pressed}")));
        builder.AddContent(1, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("b id=heard", Draw.Words(_heard)),
            Draw.Box("b id=typed", Draw.Words(_typed)), Draw.Box("b id=done", Draw.Words($"{_filled} filled, {_done} done")))));
        builder.AddMarkupContent(5, """<p><input id="word" aria-label="A word" /></p><details id="fold"><summary>More</summary>Inside</details>""");
        builder.AddContent(6, Press("press", "Press", () => _pressed++));
        builder.AddContent(7, Press("load", "Load, then open", LoadThenOpenAsync));
        builder.AddContent(8, Press("show", "Show one that goes", () => _there = true));
        foreach (var name in new[] { "words", "asks", "only", "long", "side", "one", "outer" })
            builder.AddContent(9, Draw.Part<Button>(("Opens", name), ("id", $"open-{name}"), ("ChildContent", Draw.Words($"Open {name}"))));

        builder.AddContent(10, Dialog("words", "Words", Draw.All(Typing("typing", "input"),
            Draw.Box("ul id=rows style=height:12rem;overflow:hidden", Draw.All(Enumerable.Range(1, 3 + _ticks % 4).Select(row => Draw.Box("li", Draw.Words($"row {row}"))).ToArray()))), ("Size", Size.Small), ("Foot", Closing("Cancel"))));
        builder.AddContent(11, Dialog("asks", "Asks", Draw.All(Typing("comment", "textarea"), Draw.Html("""<p id="beneath">Beneath</p>""")),
            ("Closes", CloseRule.AskFirst), ("Ask", "Discard this comment?"), ("Foot", Closing("Cancel"))));
        builder.AddContent(12, Dialog("only", "Only", Draw.Words("Said once."), ("Closes", CloseRule.OnlyByButton), ("Foot", Closing("Got it"))));
        builder.AddContent(13, Dialog("long", "Long", Lines(80), ("Foot", Closing("Close"))));
        builder.AddContent(14, Dialog("side", "Side", Draw.All(Draw.Words("Beside the list."), Orders("In here")), ("AtSide", true)));
        builder.AddContent(15, Dialog("one", "One", Draw.All(Lines(40), Draw.Part<Button>(("Opens", "two"), ("id", "open-two"), ("ChildContent", Draw.Words("Open two"))))));
        builder.AddContent(16, Dialog("two", "Two", Draw.Words("It came from One."), ("OnBack", Does(() => _heard += "back. "))));
        builder.AddContent(17, FromCode("loaded", _loaded, open => _loaded = open, Draw.All(Press("save", "Save", () => _loaded = false), Press("go-on", "Go on", () => (_loaded, _next) = (false, true)),
            Press("leave", "Save and leave", () => { _loaded = false; Leave(); }), Press("again", "Save and load again", () => { _loaded = false; Site.Refresh(true); }),
            Press("leave-later", "Save, then leave", SaveThenLeaveAsync))));
        builder.AddContent(18, FromCode("next", _next, open => _next = open, Draw.Words("It came from code."), ("OnBack", Does(() => (_loaded, _next) = (true, false)))));
        if (_there) builder.AddContent(19, FromCode("gone", true, _ => { }, Press("go", "Go", () => _there = false)));

        builder.AddContent(20, Draw.Part<Popover>(("Label", "Rest between charts"), ("OnOpened", Does(() => _filled++)), ("Opener", Opener("more", "More")),
            ("ChildContent", Draw.All(Draw.Box("p id=in-box", Draw.Words($"tick {_ticks}")), Draw.Html("""<input aria-label="Rest" />""")))));
        builder.AddContent(21, Draw.Part<Popover>(("Label", "Your peers"), ("Wide", true), ("Opener", Opener("wide", "Wide")), ("ChildContent", Draw.Words("94 of them."))));
        builder.AddContent(22, Draw.Part<Menu>(("Label", "Your comment"), ("ChildContent", Draw.All(
            Row("Edit", ("OnClick", Does(() => _done++))), Row("Copy link", ("Copies", "https://example.com/odin")), Row("Report", ("Disabled", true), ("Why", "You did already")), Row("Delete", ("Tone", Tone.Danger), ("Opens", "words"))))));
        builder.AddContent(23, Draw.Part<Menu>(("Label", "Compete"), ("Opener", Opener("compete", "Compete")), ("ChildContent", Draw.All(Row("Rivals", ("Href", "/Lab/Plain?rivals")), Row("Weekly Charts", ("Href", "/Lab/Plain?weekly"))))));
        builder.AddContent(24, Orders("Sort by", ("Opener", Opener("sort", "Sort"))));
        builder.AddContent(25, Dialog("outer", "Outer", Draw.Part<Nest>(("Name", "deep"))));
        builder.AddContent(26, Draw.Part<Popover>(("Label", "A box with more"), ("Opener", Opener("box", "Box")), ("ChildContent", Draw.Part<Nest>(("Name", "boxed")))));
        builder.AddContent(27, Draw.Part<Menu>(("Label", "A menu with more"), ("Opener", Opener("menu", "Menu")), ("ChildContent", Draw.Part<Nest>(("Name", "rowed"), ("InAMenu", true)))));
        builder.AddContent(28, Press("turn", "Turn the rows round", () => _turned = !_turned));
        builder.AddContent(29, Songs());
        builder.AddMarkupContent(30, """<div style="height: 3000px"></div>""");
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private async Task SaveThenLeaveAsync()
    {
        _loaded = false;
        StateHasChanged();
        await Task.Delay(1);
        Leave();
    }

    private void Leave() => Site.NavigateTo("/Lab/Rows", true);

    private RenderFragment Songs() => builder =>
    {
        foreach (var name in _turned ? Names.Reverse() : Names)
        {
            builder.OpenElement(0, "p");
            builder.SetKey(name);
            builder.AddContent(1, Press($"load-{name}", $"Load {name}", () => _row = name));
            builder.AddContent(2, FromCode($"row-{name}", _row == name, open => _row = open ? name : "", Typing($"type-{name}", "input")));
            builder.CloseElement();
        }
    };

    private async Task LoadThenOpenAsync()
    {
        await Task.Delay(100);
        _loaded = true;
    }

    private RenderFragment FromCode(string name, bool open, Action<bool> changed, RenderFragment body, params (string, object?)[] more) => Dialog(name, name, body,
        [("Open", open), ("OpenChanged", EventCallback.Factory.Create<bool>(this, now => { changed(now); Hear(name, now); })), .. more]);

    private RenderFragment Dialog(string name, string title, RenderFragment body, params (string Setting, object?)[] more) => Draw.Part<Dialog>(
        [("Id", name), ("Title", $"{title}, tick {_ticks}"), ("ChildContent", body), .. more.Any(each => each.Setting == "OpenChanged") ? [] : new (string, object?)[] { ("OpenChanged", EventCallback.Factory.Create<bool>(this, now => Hear(name, now))) }, .. more]);

    private void Hear(string name, bool open) => _heard += $"{name} {(open ? "opened" : "closed")}. ";

    private RenderFragment Typing(string id, string element) => builder =>
    {
        builder.OpenElement(0, element);
        builder.AddAttribute(1, "id", id);
        builder.AddAttribute(2, "aria-label", "Words");
        if (element == "textarea") builder.AddAttribute(3, "data-focus", "");
        builder.AddAttribute(4, "value", _typed);
        builder.AddAttribute(5, "oninput", EventCallback.Factory.CreateBinder<string>(this, value => _typed = value, _typed));
        builder.SetUpdatesAttributeName("value");
        builder.CloseElement();
    };

    private static RenderFragment Orders(string label, params (string, object?)[] more) => Draw.Part<Menu>([("Label", label),
        ("ChildContent", Draw.All(new[] { "Level", "Score", "Song", "BPM", "Length", "Grade", "Release", "Notes" }.Select(order => Row(order, ("Checked", order == "BPM"))).ToArray())), .. more]);

    private static RenderFragment Lines(int count) => Draw.Html(string.Concat(Enumerable.Range(1, count).Select(line => $"<p>Line {line}</p>")));

    private static RenderFragment Closing(string words) => Draw.Part<Button>(("ClosesDialog", true), ("ChildContent", Draw.Words(words)));

    private static RenderFragment Opener(string id, string words) => Draw.Part<Button>(("id", id), ("ChildContent", Draw.Words(words)));

    private static RenderFragment Row(string words, params (string, object?)[] more) => Draw.Part<MenuItem>([("ChildContent", Draw.Words(words)), .. more]);

    private RenderFragment Press(string id, string words, Action what) => Draw.Part<Button>(("OnClick", Does(what)), ("id", id), ("ChildContent", Draw.Words(words)));

    private RenderFragment Press(string id, string words, Func<Task> what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(words)));

    private EventCallback Does(Action what) => EventCallback.Factory.Create(this, what);
}
