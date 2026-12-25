using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Boxes : ComponentBase, IDisposable
{
    public const string Kept = "a secret the page had";

    private static readonly string[] Names = ["song", "slow", "trimmed", "loaded", "link", "note", "sends", "secret", "comment"];

    private readonly Dictionary<string, string> _texts = Names.ToDictionary(name => name, _ => "");
    private Timer? _timer;
    private int _ticks;
    private int _told;
    private int _entered;
    private int _came;
    private string _sent = "";
    private string? _wrong;
    private bool _asks;
    private bool _accepted;
    private string? _refused;
    private PiuLogin _login = new("TWISTR");

    protected override void OnInitialized() => (_texts["song"], _texts["secret"]) = ("night", Kept);

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:14rem;overflow:hidden", Draw.All([Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=told", Draw.Words($"told {_told}")), Draw.Box("p id=sent", Draw.Words(_sent)), Draw.Box("p id=came", Draw.Words($"{_came} letters came")),
            Draw.Box("p id=login-is", Draw.Words($"{_login.Username}, {_login.Password.Length} letters, {(_login.Remember ? "remembered" : "forgotten")}, entered {_entered}{(_asks ? ", asks" : "")}")),
            .. Names.Where(name => name != "secret").Select(name => Draw.Box($"p id=page-{name}", Draw.Words($"[{_texts[name]}]")))])));
        builder.AddContent(1, Typing("song", text => { _told++; _texts["song"] = text; }, ("InputType", TextType.Search)));
        builder.AddContent(2, Typing("slow", async text => { await Task.Delay(700); _texts["slow"] = text; }));
        builder.AddContent(3, Typing("trimmed", text => _texts["trimmed"] = text.Trim().ToUpperInvariant()));
        builder.AddContent(4, Typing("loaded", text => _texts["loaded"] = text));
        builder.AddContent(5, Press("load", "Load", async () => { await Task.Delay(300); _texts["loaded"] = "what was saved"; }));
        builder.AddContent(6, Typing("link", text => { _texts["link"] = text; _wrong = text.StartsWith("https://", StringComparison.Ordinal) ? null : "Start it with https://."; }, ("Error", _wrong), ("Note", "A link."), ("InputType", TextType.Url)));
        builder.AddContent(7, Typing("note", text => _texts["note"] = text, ("Lines", 6), ("MaxLength", 60)));
        builder.AddContent(8, Typing("sends", text => _texts["sends"] = text, ("OnEnter", Does(() => { _sent += $"{_texts["sends"]}."; _texts["sends"] = ""; }))));
        builder.AddContent(9, Typing("secret", text => _texts["secret"] = text, ("InputType", TextType.Secret)));
        builder.AddContent(10, Press("empty", "Empty them", () =>
        {
            (_texts["song"], _texts["note"]) = ("", "");
            return Task.CompletedTask;
        }));
        builder.AddContent(11, Press("another", "Another secret", () =>
        {
            _texts["secret"] = "another one";
            return Task.CompletedTask;
        }));
        builder.AddContent(12, Draw.Part<LoginFields>(("id", "login"), ("Value", _login), ("Error", _refused), ("OnEnter", Does(Import)),
            ("ValueChanged", EventCallback.Factory.Create<PiuLogin>(this, Hear))));
        builder.AddContent(13, Press("yes", "I understand", () =>
        {
            (_asks, _accepted, _login) = (false, true, _login with { Remember = true });
            return Task.CompletedTask;
        }));
        builder.AddContent(14, Press("import", "Import", () =>
        {
            Import();
            return Task.CompletedTask;
        }));
        builder.AddContent(15, Draw.Part<Button>(("Opens", "asks"), ("id", "open-asks"), ("ChildContent", Draw.Words("Comment"))));
        builder.AddContent(16, Draw.Part<Dialog>(("Id", "asks"), ("Title", "Comment"), ("Closes", CloseRule.AskFirst), ("ChildContent", Draw.All(Typing("comment", text => _texts["comment"] = text, ("Lines", 3), ("data-focus", ""))))));
        builder.AddContent(17, Press("another-chart", "Another chart", () =>
        {
            _texts["comment"] = "the other chart's";
            return Task.CompletedTask;
        }));
        builder.AddMarkupContent(18, """<p><input id="own" aria-label="A box of the page" /></p>""");
    }

    private void Hear(PiuLogin login)
    {
        _refused = null;
        _asks = login.Remember && !_accepted;
        _login = _asks ? login with { Remember = false } : login;
    }

    private void Import()
    {
        _entered++;
        _came = _login.Password.Length;
        (_refused, _login) = ("piugame.com said no.", _login with { Password = "" });
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private RenderFragment Typing(string name, Action<string> hears, params (string, object?)[] more) => Box(name, EventCallback.Factory.Create(this, hears), more);

    private RenderFragment Typing(string name, Func<string, Task> hears, params (string, object?)[] more) => Box(name, EventCallback.Factory.Create(this, hears), more);

    private RenderFragment Box(string name, EventCallback<string> hears, (string, object?)[] more) =>
        Draw.Part<TextField>([("Label", $"The {name}"), ("Value", _texts[name]), ("ValueChanged", hears), ("id", name), .. more]);

    private RenderFragment Press(string id, string words, Func<Task> what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(words)));

    private EventCallback Does(Action what) => EventCallback.Factory.Create(this, what);
}
