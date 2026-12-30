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
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Crews : SitePart, IAsyncDisposable
{
    private const string Here = "/Lab/LiveCrew";
    private const int NearAtFirst = 5;

    private readonly HashSet<Guid> _opened = [];
    private readonly HashSet<Guid> _near = [];

    private CommunityAnswers? _answers;
    private CommunityNumbers _numbers = null!;
    private IReadOnlyList<FaceHere> _faces = [];
    private IReadOnlyList<MemberHere> _roster = [];
    private string _words = "";
    private string _places = "";
    private bool _isUp;
    private bool _hasMembers;
    private int _page = 1;
    private ElementReference _root;
    private DotNetObjectReference<Crews>? _self;

    [Inject] private IStringLocalizer<App> L { get; set; } = null!;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _page = QueryHelpers.ParseQuery(new Uri(Site.Uri).Query).TryGetValue("page", out var page) ? int.Parse(page!) : 1;
        var answers = (await SampleCrews.Busy.ReadTheCrewAsync(L))!;
        var ranked = answers.Rank(BoardKind.Combined, false).ToDictionary(player => player.Here.User.Id);
        var players = answers.Players.OrderByDescending(player => player.Sessions.FirstOrDefault()?.At).ToArray();
        _faces = players.Select(player => new FaceHere(player) { Last = player.Sessions.FirstOrDefault()?.At, Played = player.Played, IsYou = player.IsYou, Days = player.DaysPlayed }).ToArray();
        _numbers = CommunityNumbers.Of(answers, players, 0, SampleCrews.Now, GlowingCharts.None, L);
        _places = JsonSerializer.Serialize(players.Select(player => ranked.TryGetValue(player.User.Id, out var row) ? new[] { row.Place, 0 } : null));
        _words = JsonSerializer.Serialize(CommunityWords.Of(answers.Stats, L), JsonSerializerOptions.Web);
        _roster = MemberHere.Of(answers, null);
        _answers = answers;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_answers == null || _self != null) return;
        _self = DotNetObjectReference.Create(this);
        var script = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/community-page.js");
        await script.InvokeVoidAsync("start", _root, _self);
        _isUp = true;
        StateHasChanged();
    }

    [JSInvokable]
    public void Turn(int page)
    {
        _page = page;
        _opened.Clear();
        StateHasChanged();
    }

    [JSInvokable]
    public void Show(int place) => Turn((place - 1) / Ranking.PerPage + 1);

    [JSInvokable]
    public void Open(Guid player)
    {
        if (_opened.Add(player)) StateHasChanged();
    }

    [JSInvokable]
    public void ComeNear(Guid[] members)
    {
        _near.UnionWith(members);
        StateHasChanged();
    }

    [JSInvokable]
    public void OpenMembers()
    {
        _hasMembers = true;
        StateHasChanged();
    }

    public ValueTask DisposeAsync()
    {
        _self?.Dispose();
        return ValueTask.CompletedTask;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(HidesAsTheSiteDoes, Draw.Part<MapStyles>(), Draw.Part<CommunityStyles>(), Element("div", _isUp ? Drawn : null, null, ("style", "height:2rem"))));
        if (_answers is not { } answers) return;
        builder.OpenElement(1, "div");
        builder.AddAttribute(2, "class", "cm-one");
        builder.AddAttribute(3, "data-cm-one", "");
        builder.AddAttribute(4, "data-cm-numbers", _numbers.Json);
        builder.AddAttribute(5, "data-cm-words", _words);
        builder.AddAttribute(6, "data-cm-places", _places);
        builder.AddElementReferenceCapture(7, root => _root = root);
        builder.AddContent(8, All(
            Draw.Part<CommunityHead>(("Answers", answers)),
            Draw.Box("section class=cm-hearth", All(
                Draw.Part<StatPicks<string>>(("Label", "What lights the faces"), ("Items", _numbers.Stats), ("Value", nameof(ActivityStat.Played)), ("data-cm-stats", ""), ("Covers", Draw.Html("<span data-cm-covers></span>"))),
                Draw.Part<FaceField<FaceHere>>(("Players", _faces), ("data-cm-field", "")),
                Draw.Part<WhoPlayed>(("Numbers", _numbers), ("Mix", MixEnum.Phoenix2)))),
            Draw.Part<Tabs>(("Label", SampleCrews.Crew), ("Items", new TabItem[] { new("Ranking", Here), new("Latest", $"{Here}?tab=latest"), new("Members", $"{Here}?tab=members") }), ("Value", Here)),
            Draw.Box("div class=cm-body data-on=ranking", All(
                Draw.Box("div data-cm-part=ranking", Draw.Part<Ranking>(("Answers", answers), ("Kind", BoardKind.Combined), ("Page", _page), ("PageHref", (Func<int, string>)(page => $"{Here}?Page={page}")), ("Opened", (RenderFragment<RankedPlayer>)Opened))),
                Draw.Box("div data-cm-part=latest", Draw.Part<LatestSessions>(("Numbers", _numbers), ("Today", answers.Today))),
                Draw.Box("div data-cm-part=members", _hasMembers ? Members(answers) : null))),
            Draw.Html("<span role=\"status\" data-cm-aloud></span>")));
        builder.CloseElement();
    }

    private RenderFragment Opened(RankedPlayer player) => Element("div", Draw.Words(_opened.Contains(player.Here.User.Id) ? "Top charts" : "Not asked for yet"), null, ("class", "cm-open"), ("data-cm-open", player.Here.User.Id));

    private RenderFragment Members(CommunityAnswers answers) => All(
        Draw.Part<TextField>(("Label", "Find a member"), ("InputType", TextType.Search), ("data-cm-find", "")),
        Draw.Box("ul class=cm-roster data-cm-roster", All([
            .. _roster.Select((member, at) => Draw.Part<MemberRow>(("Member", member), ("Answers", answers), ("IsNear", at < NearAtFirst || _near.Contains(member.Here.User.Id)))), Draw.Html("<li data-cm-nobody hidden>Nobody by that name.</li>")
        ])),
        Draw.Part<Button>(("hidden", "true"), ("data-cm-more", "")));
}
