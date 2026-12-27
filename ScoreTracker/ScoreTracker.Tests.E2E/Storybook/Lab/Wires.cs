using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Wires : ComponentBase, IDisposable
{
    private const string Refused = "five";

    private const int RowsComeAt = 3;

    private static readonly string[] Shared = ["one", "two", "three", "four", "five", "six"];
    private static readonly TimeSpan ASave = TimeSpan.FromMilliseconds(300);

    private readonly HashSet<string> _off = [];
    private readonly List<string> _heard = [];

    private Timer? _timer;
    private int _ticks;
    private bool _hasSeven;
    private bool _isLong;
    private string? _open;

    [SupplyParameterFromQuery]
    public bool Late { get; set; }

    public static RenderFragment EveryKind => Draw.Part<LineMap>(("Label", "Every kind"), ("id", "map"), ("Start", new MapStop("Players") { OnAPhone = Draw.Part<Button>(("ChildContent", Draw.Words("Link Discord"))) }), ("Middle", new MapStop("PIU Scores") { Href = "#" }), ("End", new MapStop("Your tool") { Href = "#" }),
        ("In", new[] { Kind(LineKind.Picked), Kind(LineKind.Shared), Kind(LineKind.Careful) with { Current = true }, Kind(LineKind.CouldBe) }), ("Out", new[] { Kind(LineKind.Waiting), Kind(LineKind.Broken) with { Tone = Tone.Danger }, Kind(LineKind.Off) with { Back = true } }),
        ("ChildContent", Draw.Html("<p id=\"shown\" style=\"margin:0;height:3rem\">What it shows</p>")));

    public static RenderFragment LongWords => Draw.Part<LineMap>(("Label", "Long words"), ("id", "map"), ("Start", new MapStop("Players")), ("Middle", new MapStop("PIU Scores") { Href = "#" }), ("End", new MapStop("WWWWWWWWWWWWWWWWWWWW’s tool") { Href = "#" }),
        ("In", new[] { Kind(LineKind.Broken) with { Tone = Tone.Danger, Note = Draw.Words("Add a license, see https://docs.example.com/en/repositories/managingyourrepositorys/licensing/adding_a_license_to_a_repository") } }), ("Out", new[] { Kind(LineKind.Picked) }));

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=heard", Draw.Words(string.Join(" | ", _heard))),
            Draw.Box("p id=on", Draw.Words(string.Join(", ", Shared.Where(name => !_off.Contains(name))))))));
        builder.AddContent(1, Draw.Part<Button>(("id", "seven"), ("OnClick", EventCallback.Factory.Create(this, () => _hasSeven = !_hasSeven)), ("ChildContent", Draw.Words("Seven"))));
        builder.AddContent(2, Draw.Part<Button>(("id", "words"), ("OnClick", EventCallback.Factory.Create(this, () => _isLong = !_isLong)), ("ChildContent", Draw.Words("Longer words"))));
        builder.AddContent(3, Draw.Part<LineBoard>(("Label", "Who reads"), ("id", "board"), ("OnSwitch", EventCallback.Factory.Create<SwitchedLines>(this, SaveAsync)),
            ("Hub", Draw.All(Draw.Part<LineStart>(("Id", "own"), ("Kind", LineKind.Picked), ("Name", "PlayerOne")), Draw.Part<LineStart>(("Id", "all"), ("Kind", LineKind.Shared), ("Name", "Everything")))),
            ("ChildContent", Draw.All(Rows(Row("asks", "own", null, null, Asking), Row("own", "own", LineKind.Picked)),
                Late && _ticks < RowsComeAt ? Draw.Html("<p>Loading</p>") : Rows([.. Shared.Select(name => Row(name, "all", LineKind.Shared, $"{name} can read")), .. _hasSeven ? [Row("seven", "all", LineKind.Shared, "seven can read")] : Array.Empty<RenderFragment>()])))));
        builder.AddMarkupContent(4, "<div style=\"height:80rem\"></div>");
    }

    private static MapLine Kind(LineKind kind) => new($"{kind}", $"{kind}", kind, "#") { State = Draw.Words("So it stands"), Note = Draw.Words("A sentence about it") };

    private static RenderFragment Rows(params RenderFragment[] rows) => Draw.Part<ScoreTracker.Components.Panel>(("Flush", true), ("ChildContent", Draw.Box("ul class=piu-list", Draw.All(rows))));

    private RenderFragment Row(string name, string from, LineKind? kind, string? label = null, RenderFragment? actions = null) => builder =>
    {
        builder.OpenComponent<ListRow>(0);
        builder.SetKey(name);
        builder.AddComponentParameter(1, "Title", _isLong && name == "two" ? "two, which reads your scores, your plates and your profile, on every mix there is, and tells you once a week what became of them" : name);
        builder.AddComponentParameter(2, "OnClick", EventCallback.Factory.Create(this, () => _open = _open == name ? null : name));
        builder.AddComponentParameter(3, "Under", _open == name ? Draw.Html($"<p id=\"about-{name}\" style=\"margin:0;height:4rem\">About {name}</p>") : null);
        builder.AddComponentParameter(4, "Lead", Draw.Part<LineEnd>(("Id", name), ("From", from), ("Kind", kind), ("Label", label), ("Off", _off.Contains(name)), ("ChildContent", Draw.Part<Monogram>(("Name", name)))));
        builder.AddComponentParameter(5, "Actions", actions);
        builder.AddComponentParameter(6, "id", $"row-{name}");
        builder.CloseComponent();
    };

    private RenderFragment Asking => Draw.Part<ConfirmButton>(("Question", "Let it read your scores, your plates and your profile?"), ("Note", "It can’t change anything."), ("Yes", "Connect it"), ("No", "Not now"),
        ("OnConfirm", EventCallback.Factory.Create(this, () => { })), ("ChildContent", Draw.Words("Connect")));

    private async Task SaveAsync(SwitchedLines lines)
    {
        _heard.Add($"{string.Join(", ", lines.Ids)} {(lines.On ? "on" : "off")}");
        await Task.Delay(ASave);
        foreach (var name in lines.Ids.Where(name => name != Refused || lines.On))
            if (lines.On) _off.Remove(name);
            else _off.Add(name);
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
