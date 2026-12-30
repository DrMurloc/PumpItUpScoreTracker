using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.Randomizer;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Randomizers : SitePart
{
    public const int Dealt = 13;

    private const string Script = "./js/chart-randomizer.js";
    private const string OnMatch = "on=match";

    private static readonly Chart[] Charts = [SampleCharts.Odin, SampleCharts.Cleaner, SampleCharts.FourNt, SampleCharts.See, SampleCharts.Altale, SampleCharts.Paradoxx, SampleCharts.SolveMyHurt,
        SampleCharts.StarCommand, SampleCharts.NeoCatharsis, SampleCharts.Dancing, SampleCharts.EightSix, SampleCharts.Digitalis, SampleCharts.AltaleSingle, SampleCharts.ParadoxxLower];

    private readonly Dictionary<Guid, DrawCardState> _marks = [];
    private readonly MarkSteps _steps = new();
    private readonly List<OpenCard> _cards = [];

    private ElementReference _root;
    private IJSObjectReference? _script;
    private Guid? _asked;
    private string _stands = "";
    private bool _isInMatch;
    private bool _isWhole;
    private bool _isUp;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    private string? Shown => _isInMatch ? "match" : null;

    protected override void OnInitialized()
    {
        _isInMatch = Site.Uri.Contains(OnMatch, StringComparison.Ordinal);
        _cards.AddRange(Charts.Take(Dealt).Select(CardOf));
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        var self = DotNetObjectReference.Create(this);
        _script = await Browser.InvokeAsync<IJSObjectReference>("import", Script);
        await _script.InvokeVoidAsync("start", _root, self);
        await _script.InvokeVoidAsync("follow", self, Shown);
        _isUp = true;
        StateHasChanged();
    }

    [JSInvokable]
    public void Stands(bool isAtADesk)
    {
        _stands = isAtADesk ? "at a desk" : "in a hand";
        StateHasChanged();
    }

    [JSInvokable]
    public void Close()
    {
        _isWhole = false;
        StateHasChanged();
    }

    [JSInvokable]
    public string? Went(string? on)
    {
        _isInMatch = on != null;
        StateHasChanged();
        return Shown;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Part<RandomizerStyles>());
        builder.AddContent(1, Draw.Box("p style=height:1.5rem;margin:0;overflow:hidden", All(_isUp ? Drawn : null, Draw.Box("b id=stands", Draw.Words(_stands)))));
        builder.OpenElement(2, "div");
        foreach (var (name, value) in new (string, object)[] { ("class", "rz"), ("hidden", _isInMatch), ("data-settles", true), ("data-form", _isWhole ? "whole" : "small"), ("data-rz-look", "tile"), ("data-rz-rows", 0) }) builder.AddAttribute(3, name, value);
        builder.AddElementReferenceCapture(4, root => _root = root);
        builder.AddContent(5, Draw.Part<PageFrame>(("ChildContent", All(Head, Controls, Cards, Rules))));
        builder.CloseElement();
        if (_isInMatch)
            builder.AddContent(6, Draw.Part<TheMatch>(("Title", "Finals"), ("Steps", _steps), ("Mix", MixEnum.Phoenix2), ("WayOut", "Back to the draw"), ("Cards", MatchCard.Of(_cards.Select(card => (card.Id, card.ChartId, _marks.GetValueOrDefault(card.Id))), Charts.ToDictionary(chart => chart.Id))),
                ("OnMark", Hears<IReadOnlyDictionary<Guid, DrawCardState>>(marks => { foreach (var (card, mark) in marks) _marks[card] = mark; })), ("OnLeave", Does(() => ShowAsync(false)))));
    }

    private RenderFragment Head => Draw.Box("div class=rz-head", Draw.Part<Menu>(("Label", "More"), ("ChildContent", All(
        Draw.Part<MenuItem>(("OnClick", Does(StartAsync)), ("ChildContent", Draw.Words("Start a match"))),
        Draw.Part<MenuItem>(("Opens", "rules"), ("ChildContent", Draw.Words("How cards are dealt")))))));

    private RenderFragment Controls => Draw.Part<Dock>(("Main", Draw.Box("div class=rz-deck", All(
        Draw.Box("section class=rz-board", All(Element("textarea", null, null, ("aria-label", "Which charts")), Press("Levels", () => _isWhole = true, ("id", "levels")))),
        Draw.Box("div class=rz-go", Draw.Box("div class=rz-draw", Draw.Part<Button>(("Kind", Kind.Primary), ("Icon", IconName.Shuffle), ("Block", true), ("ChildContent", Draw.Html("""<span class="whole">Draw 13</span><span class="short">Draw</span>""")))))))));

    private RenderFragment Cards => Draw.Box("div class=rz-cards", All(builder =>
    {
        builder.OpenElement(0, "ol");
        builder.AddAttribute(1, "class", "rz-line");
        foreach (var (card, at) in _cards.Select((card, at) => (card, at)))
        {
            builder.OpenComponent<DrawnChart>(2);
            builder.SetKey(card.Id);
            foreach (var (name, value) in new (string, object)[] { ("Chart", ChartOf(card)), ("Mix", MixEnum.Phoenix2), ("Number", at + 1), ("Opens", MenuOf(card.Id)), ("OnMenu", Does(() => _asked = card.Id)), ("data-card", card.Id) }) builder.AddComponentParameter(3, name, value);
            builder.CloseComponent();
        }

        builder.AddMarkupContent(4, """<li class="rz-more"><button type="button">One more</button></li>""");
        builder.CloseElement();
    }, _cards.Find(card => card.Id == _asked) is { } asked ? MenuFor(asked) : null));

    private RenderFragment MenuFor(OpenCard card) => builder =>
    {
        builder.OpenComponent<CardMenu>(0);
        builder.SetKey(card.Id);
        var place = _cards.IndexOf(card);
        foreach (var (name, value) in new (string, object)[]
                 {
                     ("Id", MenuOf(card.Id)), ("Card", card), ("Chart", ChartOf(card)), ("Mix", MixEnum.Phoenix2), ("Facts", ""), ("Place", place), ("Of", _cards.Count), ("MayGo", true),
                     ("OnSwap", Does(() => _cards[place] = CardOf(Charts[^1]))), ("OnTakeOut", Does(() => { _cards.Remove(card); })), ("OnMove", Hears<int>(to =>
                     {
                         _cards.Remove(card);
                         _cards.Insert(to, card);
                     }))
                 }) builder.AddComponentParameter(1, name, value);
        builder.CloseComponent();
    };

    private RenderFragment Rules => Draw.Part<Dialog>(("Id", "rules"), ("Title", "How cards are dealt"), ("ChildContent", Press("Easiest first", async () => await _script!.InvokeVoidAsync("dropTheLink"))));

    private static OpenCard CardOf(Chart chart) => new(Guid.NewGuid(), chart.Id, DrawBucket.From(1, Dealt, "level = S22"));

    private static Chart ChartOf(OpenCard card) => Charts.First(chart => chart.Id == card.ChartId);

    private static string MenuOf(Guid card) => $"rz-{card:N}";

    private async Task StartAsync()
    {
        await _script!.InvokeVoidAsync("dropTheLink");
        await ShowAsync(true);
    }

    private async Task ShowAsync(bool isInMatch)
    {
        _isInMatch = isInMatch;
        await _script!.InvokeVoidAsync("go", Shown);
    }
}

public sealed class WatchedDraws : SitePart
{
    private ElementReference _root;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await (await Browser.InvokeAsync<IJSObjectReference>("import", "./js/chart-randomizer.js")).InvokeVoidAsync("play", _root);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Part<RandomizerStyles>());
        builder.OpenElement(1, "div");
        builder.AddAttribute(2, "class", "rz rz-watch");
        builder.AddAttribute(3, "data-rz-screen", true);
        builder.AddElementReferenceCapture(4, root => _root = root);
        builder.AddContent(5, Draw.Part<PageFrame>(("Width", Width.Full), ("ChildContent", All(Draw.Box("div class=rz-live", Drawn),
            Draw.Part<CardsInPlay>(("Mix", MixEnum.Phoenix2), ("Cards", Enumerable.Range(1, Randomizers.Dealt).Select(at => new MatchCard(new Guid(at, 0, 0, new byte[8]), SampleCharts.Odin, at, DrawCardState.None)).ToArray()))))));
        builder.CloseElement();
    }
}
