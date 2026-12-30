using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.Randomizer;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Brackets : SitePart
{
    public const int Matches = 9;

    private const string Here = "/Lab/LiveBracket";
    private const string MarksIt = "?on=match";
    private const string SetsIt = "?preset=";

    private ElementReference _root;
    private IJSObjectReference? _script;
    private string? _match;
    private string _view = "";
    private string _whosPlaying = "";
    private string _isCopied = "";
    private int _looks;
    private bool _isEnded;
    private bool _asksForANewMatch;
    private bool _isUp;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    private string Address => $"{Here}{(_match == null ? "" : $"/Match/{_match}")}{_view}";

    protected override void OnInitialized() => Read(Site.Uri);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await (await Browser.InvokeAsync<IJSObjectReference>("import", "./js/chart-randomizer.js")).InvokeVoidAsync("play", _root);
        _script = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/tournament.js");
        await _script.InvokeVoidAsync("open", _root, DotNetObjectReference.Create(this), Address);
        _isUp = true;
        StateHasChanged();
    }

    [JSInvokable]
    public string Went(string address)
    {
        var (match, isAway) = (_match, _view.Length > 0);
        Read(new Uri(new Uri(Site.BaseUri), address).ToString());
        _ = CameAsync(match, isAway);
        return Address;
    }

    [JSInvokable]
    public string Look()
    {
        _looks++;
        if (_isEnded) _view = "";
        StateHasChanged();
        return Address;
    }

    [JSInvokable]
    public Task Shut() => _match != null && _view.Length == 0 ? ToAsync("leave", null, "") : Task.CompletedTask;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(Draw.Part<RandomizerStyles>(), Draw.Part<TournamentStyles>()));
        builder.AddContent(1, Draw.Box("p style=height:1.5rem;margin:0;overflow:hidden", All(_isUp ? Drawn : null, Draw.Box("b id=looks", Draw.Words(_looks)), Draw.Box("b id=copied", Draw.Words(_isCopied)))));
        builder.OpenElement(2, "div");
        foreach (var (name, value) in new (string, object)[] { ("class", "rz rz-tour"), ("hidden", _view.Length > 0) }) builder.AddAttribute(3, name, value);
        builder.AddElementReferenceCapture(4, root => _root = root);
        builder.AddContent(5, Draw.Part<PageFrame>(("ChildContent", All(Draw.Box("div class=rz-live", Head), TheMatches, NewMatch, Draw.Part<Dialog>(("Id", "rz-edit"), ("Title", "Edit this match"), ("ChildContent", Draw.Words("Its name")))))));
        builder.CloseElement();
        builder.AddContent(6, _view == MarksIt ? Draw.Box("div id=marking", Press("All the matches", () => ToAsync("leave", _match, ""))) : _view.Length > 0 ? Setting : null);
    }

    private RenderFragment Head => All(
        Draw.Part<Button>(("Opens", "rz-new"), ("ChildContent", Draw.Words("New match"))),
        _match == null ? null : Draw.Part<Button>(("Opens", "rz-edit"), ("ChildContent", Draw.Words("Edit this match"))),
        _match == null ? null : Press("Protect and veto", () => ToAsync("go", _match, MarksIt)),
        Press("It ends elsewhere", () => _isEnded = true),
        Press("Copy the invite", async () => _isCopied = await _script!.InvokeAsync<bool>("copies", "https://made-up/invite") ? "copied" : "refused"));

    private RenderFragment TheMatches => Element("ul", builder =>
    {
        foreach (var match in Enumerable.Range(1, Matches).Select(at => new DrawDto(new Guid(at, 0, 0, new byte[8]), new Guid(at, 0, 0, new byte[8]), MixEnum.Phoenix2, null, [], $"Pools #{at}")).OrderByDescending(match => $"{match.Slug}" == _match))
        {
            builder.OpenComponent<MatchOnThePage>(0);
            builder.SetKey(match.Slug);
            foreach (var (name, value) in new (string, object)[]
                     {
                         ("Match", match), ("Cards", Enumerable.Range(1, 5).Select(at => new MatchCard(new Guid(at, 0, 0, new byte[8]), SampleCharts.Odin, at, DrawCardState.None)).ToArray()),
                         ("IsLarge", $"{match.Slug}" == _match), ("ShowsItsCards", _match == null), ("OnPress", Does(() => $"{match.Slug}" == _match ? ToAsync("leave", null, "") : ToAsync(_match == null ? "go" : "turn", $"{match.Slug}", "")))
                     }) builder.AddComponentParameter(1, name, value);
            builder.CloseComponent();
        }
    }, null, ("class", "rz-on"), ("data-large", _match != null));

    private RenderFragment NewMatch => Draw.Part<Dialog>(("Id", "rz-new"), ("Title", "New match"), ("Open", _asksForANewMatch), ("OpenChanged", Hears<bool>(isOpen => _asksForANewMatch = isOpen)), ("ChildContent", All(
        Draw.Part<TextField>(("Label", "Who’s playing"), ("Value", _whosPlaying), ("ValueChanged", Hears<string>(who => _whosPlaying = who))),
        Draw.Box("ul class=piu-list", Draw.Part<ListRow>(("Title", "Pools"), ("OnClick", Does(() =>
        {
            _asksForANewMatch = false;
            return ToAsync("go", null, $"{SetsIt}Pools");
        })))))));

    private RenderFragment Setting => Draw.Box("div id=setting", All(
        Press("Rename", () => ToAsync("turn", null, $"{SetsIt}Pool%20stage")),
        Press("Save", async () =>
        {
            await ToAsync("leave", null, "");
            await _script!.InvokeVoidAsync("opens", "rz-new");
        })));

    private void Read(string address)
    {
        var at = new Uri(address);
        (_match, _view) = (at.Segments.Length > 4 ? at.Segments[^1] : null, at.Query);
    }

    private async Task ToAsync(string how, string? match, string view)
    {
        var (was, isAway) = (_match, _view.Length > 0);
        (_match, _view) = (match, view);
        await _script!.InvokeVoidAsync(how, Address);
        await CameAsync(was, isAway);
    }

    private async Task CameAsync(string? was, bool wasAway)
    {
        StateHasChanged();
        await Task.Yield();
        if (_view.Length > 0) await _script!.InvokeVoidAsync("rise");
        else if (was != _match || wasAway) await _script!.InvokeVoidAsync("came", _match, was);
    }
}
