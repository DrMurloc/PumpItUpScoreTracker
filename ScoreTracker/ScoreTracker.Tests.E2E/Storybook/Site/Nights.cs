using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Nights : SitePart
{
    private SessionsAnswers _answers = null!;

    [Inject] private FeatureGate Features { get; set; } = null!;

    [Inject] private IStringLocalizer<App> L { get; set; } = null!;

    [Parameter] public bool IsLive { get; set; }

    protected override async Task OnInitializedAsync() => _answers = await SampleNights.All.ReadAsync(SessionsAddress.SessionIn(Site.Uri), Features);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Part<SkylineStyles>());
        builder.AddContent(1, Draw.Box("div class=sn-page", All(
            Draw.Box("div data-sn-first", Draw.Part<SessionsView>(("Answers", _answers), ("LightsUp", true), ("Importing", new ImportWords(L, "piugame.com")))),
            IsLive ? Draw.Live<LiveNights>(("OpensTheOptions", SessionsAddress.AsksForTheOptions(Site.Uri))) : null)));
        builder.AddContent(2, Draw.Html("""<script src="js/sessions.js"></script>"""));
    }
}

public sealed class LiveNights : SitePart
{
    private SessionsAnswers? _answers;
    private LaterAnswers _later = LaterAnswers.None;
    private ImportRun? _run;
    private bool _hasChanged;
    private bool _asksForTheLogin;
    private bool _asksForACard;
    private bool _showsTheOptions;
    private bool _isRead = true;
    private bool _isRefused;
    private PiuLogin _login = new();

    [Parameter] public bool OpensTheOptions { get; set; }

    [Inject] private FeatureGate Features { get; set; } = null!;

    [Inject] private IStringLocalizer<App> L { get; set; } = null!;

    [Inject] private IUiSettingsAccessor Settings { get; set; } = null!;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _answers = await SampleNights.All.ReadAsync(SessionsAddress.SessionIn(Site.Uri), Features);
        _showsTheOptions = OpensTheOptions;
        StateHasChanged();
        await AnswerAsync();
        _later = SampleNights.All.Later;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (_answers == null) return;
        builder.AddContent(0, Draw.Box("div data-sn-live", Draw.Part<SessionsView>(("Answers", _answers), ("Later", _later), ("LightsUp", _hasChanged), ("Run", _run), ("Importing", new ImportWords(L, "piugame.com")),
            ("OnImport", Does(() => _asksForTheLogin = true)), ("OnOptions", Does(() => _showsTheOptions = true)), ("OnShow", EventCallback.Factory.Create<SkylineSession>(this, ShowAsync)))));
        builder.AddContent(1, Draw.Box("div style=position:absolute;top:0;height:0;overflow:hidden", All(Drawn, Draw.Box("i id=offer", Draw.Words(Settings.GetSetting(HardmodeOffer.DismissedKey).Result ?? "still offered")))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "options"), ("Title", "Import options"), ("Open", _showsTheOptions), ("OpenChanged", Hears<bool>(open => _showsTheOptions = open)), ("ChildContent", Draw.Words("Four of them"))));
        builder.AddContent(3, Draw.Part<Dialog>(("Id", "login"), ("Title", "Import"), ("Open", _asksForTheLogin), ("OpenChanged", Hears<bool>(open => _asksForTheLogin = open)), ("ChildContent", _asksForTheLogin ? Login : null)));
        builder.AddContent(4, Draw.Part<Dialog>(("Id", "read"), ("Title", "A story with a chart"), ("Open", !_isRead), ("OpenChanged", Hears<bool>(open => _isRead = !open)), ("data-sn-story", ""),
            ("ChildContent", All(Press("Open its chart", () => _isRead = true, ("id", "chart")), Draw.Html("""<div style="height:200rem"></div>""")))));
        builder.AddContent(5, Press("Close the chart", () => _isRead = false, ("id", "chart-closes")));
    }

    private RenderFragment Login => Draw.Box("div data-sn-login", All(
        _asksForACard
            ? All(Draw.Box("p class=ask", Draw.Words("Choose a game card.")), Draw.Part<ChoiceCards<string>>(("Items", new Choice<string>[] { new("one", "NIGHTJAR"), new("two", "KESTREL9") }), ("Value", "one")))
            : Draw.Part<LoginFields>(("data-focus", ""), ("Value", _login), ("ValueChanged", Hears<PiuLogin>(login => _login = login)), ("Error", _isRefused ? "They didn’t take it." : null)),
        Press("Go", Enter)));

    private void Enter()
    {
        _isRefused = _login.Password == "wrong";
        if (_isRefused) return;
        if (!_asksForACard)
        {
            _asksForACard = true;
            return;
        }

        (_asksForTheLogin, _run) = (false, new ImportRun(_answers!.Skyline, "NIGHTJAR"));
    }

    private async Task ShowAsync(SkylineSession session)
    {
        (_answers, _hasChanged) = (await _answers!.ShowAsync(session, SampleNights.Now, SampleNights.All), true);
        await Browser.InvokeVoidAsync("history.replaceState", null, "", $"/Lab/LiveNights?session={session.Id}");
    }
}
