using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.CommunityMap;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class CrewMap : SitePart
{
    private static readonly DayBar[] FourWeeks = Enumerable.Repeat(new DayBar(0, ""), 28).ToArray();

    private MapAnswers? _answers;
    private MapNumbers _numbers = null!;
    private MapTurn _turn = new(0, null);
    private string _words = "";
    private string? _inside;
    private string? _home;
    private bool _hasScript;
    private bool _asksForTheState;

    [Inject] private IStringLocalizer<App> L { get; set; } = null!;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        var answers = await SampleCrews.Usual.ReadTheMapAsync(L);
        _inside = QueryHelpers.ParseQuery(new Uri(Site.Uri).Query).TryGetValue("place", out var place) ? place : (string?)null;
        _words = JsonSerializer.Serialize(MapWords.Of(answers.Stats, L), JsonSerializerOptions.Web);
        _numbers = MapNumbers.Of(answers, _turn, SampleCrews.Now);
        _answers = answers;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await Browser.InvokeVoidAsync("import", "./js/community-map.js");
        _hasScript = true;
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(HidesAsTheSiteDoes, Draw.Part<MapStyles>()));
        if (_answers is not { } answers || !_hasScript) return;
        builder.AddContent(1, Draw.Box("div style=height:4rem;overflow:hidden", All(Drawn, Press("Turn to Peru", () => TurnTo("Peru"), ("id", "peru")), Press("Live in Oregon", () => LiveIn("Oregon"), ("id", "lives-in-oregon")), Press("Make one", () => { }, ("Opens", "make"), ("id", "open-make")), Press("Set your home", () => _asksForTheState = false, ("Opens", "home"), ("id", "open-home")))));
        builder.AddContent(2, Element("div", All(
            Draw.Html("<p data-cm-lede></p>"),
            Draw.Part<StatPicks<string>>(("Label", "What lights the map"), ("Items", answers.Stats.Select(stat => new Choice<string>(stat.ToString(), "")).ToArray()), ("Value", nameof(ActivityStat.Played)), ("data-cm-stats", ""),
                ("Covers", Draw.Html("<span data-cm-covers></span>")), ("End", All(answers.OnTheMap.Where(group => group.Inside.Count > 0).Prepend(answers.World).Select(group => Element("a", Draw.Words(group.Name), null, ("href", $"/Lab/Rows?{group.Key}"), ("data-cm-rank", group.Key))).ToArray()))),
            Draw.Box("div class=cm-world", Draw.Part<LightMap>(("Label", "Where people play"), ("Places", answers.OnTheMap.Select(OnTheMap).ToArray()), ("World", AtTheFoot(answers.World)), ("Communities", answers.Communities.Select(AtTheFoot).ToArray()),
                ("Legend", new LightLegend("today", "last 7 days", "before")), ("Inside", _inside), ("You", _home), ("data-cm-map", ""))),
            Draw.Box("div class=cm-now data-cm-now", All([
                .. answers.Groups.Where(group => group.Kind == GroupKind.World || group.Counted.Players > 0).Select(group => Draw.Part<GroupCard>(("Group", group), ("Answers", answers), ("Ranking", $"/Lab/Rows?{group.Key}"))),
                Draw.Part<LatestRow>(("Lines", _numbers.Lines), ("Mix", MixEnum.Phoenix2), ("Charts", answers.Charts))
            ])),
            Draw.Part<DayBars>(("Days", FourWeeks), ("Today", answers.Today), ("data-cm-days", "")),
            Draw.Html("""<ul style="margin-top:60rem"><li class="cm-onmap"><button type="button" data-cm-visit="Oregon">Find Oregon</button></li></ul><span role="status" data-cm-aloud></span>""")), null,
            ("class", "cm-home"), ("data-cm", ""), ("data-cm-numbers", _numbers.Json), ("data-cm-words", _words), ("data-cm-inside", _inside)));
        builder.AddContent(3, Draw.Part<Dialog>(("Id", "make"), ("Title", "Create a community"), ("ChildContent", Draw.Html("""<input id="name" aria-label="Name" />"""))));
        builder.AddContent(4, Draw.Part<Dialog>(("Id", "home"), ("Title", _asksForTheState ? "Set your state" : "Set your country"), ("ChildContent", All(
            _asksForTheState ? Draw.Html("""<p id="state" tabindex="-1" data-cm-asking>Which state?</p>""") : Press("United States", () => _asksForTheState = true, ("id", "country")),
            Press("Not now", () => TurnTo("Oregon"), ("ClosesDialog", true), ("id", "not-now"))))));
    }

    private void LiveIn(string place)
    {
        _home = place;
        TurnTo(null);
    }

    private void TurnTo(string? place)
    {
        _turn = new MapTurn(_turn.Number + 1, place);
        _numbers = MapNumbers.Of(_answers!, _turn, SampleCrews.Now);
    }

    private static LightPlace OnTheMap(MapGroup group) => new(group.Key, group.Name, group.Place is { } place ? PlaceSigns.LettersOf(place) : "", group.Place?.X ?? 0, group.Place?.Y ?? 0)
    {
        About = "", Said = "", Lights = group.Counted.Players, HasStates = group.Kind == GroupKind.Country && group.Inside.Count > 0, Inside = group.Inside.Select(OnTheMap).ToArray()
    };

    private static LightCommunity AtTheFoot(MapGroup group) => new(group.Key, group.Name)
    {
        About = "", Said = "", Lights = group.Counted.Players, Homes = group.Kind == GroupKind.Community ? MapNumbers.HomesOf(group.Community!) : new Dictionary<string, int>()
    };
}
