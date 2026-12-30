using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Tools : SitePart
{
    private const string Here = "/Lab/LiveTool";
    private const string PageId = "tool-page";
    private const string DialogId = "leave-the-key";
    private const string Kept = "What to play next";

    private DotNetObjectReference<Tools>? _self;
    private IJSObjectReference? _script;
    private IJSObjectReference? _keyScript;
    private Uri _address = null!;
    private string _typed = Kept;
    private string? _key;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    private string Part => _address.Fragment.Length > 0 ? _address.Fragment[1..] : _address.Query.Split('&')[0].TrimStart('?');

    protected override void OnInitialized() => _address = new Uri(Site.Uri);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            _script = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/tool-page.js");
            await _script.InvokeAsync<string>("start", _self, PageId, new[] { Here });
            StateHasChanged();
        }

        if (_key != null && _keyScript == null)
        {
            _keyScript = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/new-key.js");
            await _keyScript.InvokeVoidAsync("start", DialogId, Here);
        }
    }

    [JSInvokable]
    public void Turn(string address)
    {
        _address = new Uri(address);
        if (Part != "directory") _typed = Kept;
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(Draw.Part<ToolPageStyles>(), Draw.Box("div style=height:2rem", _script == null ? null! : Drawn)));
        builder.AddContent(1, Element("div", All(
            Draw.Part<TextLink>(("Href", "/Lab/Rows"), ("ChildContent", Draw.Words("Community Tools"))),
            Draw.Part<LineMap>(("Label", "The lines of a tool"), ("Start", new MapStop("Players") { Href = $"{Here}?ways", Opens = "Ways in", Current = Part == "ways" }), ("Middle", new MapStop("PIU Scores") { Href = $"{Here}?ran", Opens = "What ran", Current = Part == "ran" }),
                ("End", new MapStop("The tool") { Href = $"{Here}?code", Opens = "Code for it", Current = Part == "code" }), ("In", new[] { Line("new", "A new tool", "?new"), Line("directory", "Directory", "#directory") }), ("Out", new[] { Line("keys", "Keys", "?keys") }),
                ("ChildContent", Part.Length == 0 ? null : Element("section", All(Draw.Box("h2 class=piu-h2", Draw.Words($"What {Part} shows")), Inside), Part))),
            _key == null ? null : Draw.Part<Dialog>(("Id", DialogId), ("Title", "Leave without this key?"), ("Foot", All(
                Draw.Part<Button>(("ClosesDialog", true), ("data-gives-up", ""), ("ChildContent", Draw.Words("Leave"))), Draw.Part<Button>(("Href", $"{Here}?keys"), ("data-to-key", ""), ("ChildContent", Draw.Words("Back to the key"))))))), null, ("id", PageId)));
    }

    private RenderFragment? Inside => Part switch
    {
        "directory" => All(
            Draw.Part<TextField>(("Label", "Description"), ("Value", _typed), ("ValueChanged", Hears<string>(typed => _typed = typed))),
            Draw.Box("span class=tp-asks", Draw.Part<Button>(("Href", "https://discord.gg/made-up"), ("target", "_blank"), ("ChildContent", Draw.Words("Ask on Discord")))),
            Draw.Part<SaveBar>(("Changes", _typed == Kept ? 0 : 1), ("OnUndo", Does(() => _typed = Kept)))),
        "keys" => All(
            Press("Create key", () => _key = $"key {Guid.NewGuid():N}"),
            Element("pre", Draw.Words(_key ?? "none"), null, ("id", "key")),
            Draw.Html("""<a href="/Search/Songs/phoenix-2/x" download>Download the guide</a>"""),
            Press("Verify it", async () => await _script!.InvokeVoidAsync("goTo", "verify")),
            Draw.Html("""<div style="height:120rem"></div><div id="verify"><button type="button">Verify</button></div>""")),
        _ => null
    };

    private MapLine Line(string id, string name, string address) => new(id, name, LineKind.Picked, $"{Here}{address}") { Current = Part == id };
}
