using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Account.Settings;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Accounts : SitePart, IAsyncDisposable
{
    private const string PageId = "account-page";
    private const string SheetId = "account-setting";
    private const int ImportsAtFirst = 3;
    private const int ImportsInAll = 5;

    private static readonly User Nightjar = new(Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75"), "NIGHTJAR", true, null, PictureOf(1), null);
    private static readonly AvatarRecord[] Avatars = Enumerable.Range(1, 40).Select(at => new AvatarRecord($"Avatar {at:000}", [MixEnum.Phoenix2], [new AvatarPictureRecord(PictureOf(at), [MixEnum.Phoenix2], [PictureOf(at)])])).ToArray();

    private static readonly Part Name = new("name", "Your name and picture");
    private static readonly Part Visibility = new("visibility", "Who sees you");
    private static readonly Part Theme = new("theme", "Site colors");
    private static readonly Part Data = new("data", "Your data");
    private static readonly Part SignIn = new("signin", "Signing in");
    private static readonly Part Undo = new("undo", "Undo an import", Data);
    private static readonly Part Delete = new("delete", "Delete scores", Data);
    private static readonly Part Leave = new("leave", "Delete your account", Data);
    private static readonly Part Merge = new("merge", "Merge two accounts", Data);
    private static readonly Part[] Rows = [Name, Visibility, Theme, Data, SignIn];
    private static readonly Part[] Parts = [.. Rows, Undo, Delete, Leave, Merge];

    private DotNetObjectReference<Accounts> _self = null!;
    private AccountChanges _account = null!;
    private IJSObjectReference? _script;
    private Part? _open;
    private bool? _isWide;
    private int _visit;
    private string? _typed;
    private AvatarPicture? _touched;
    private bool _goesPrivate;
    private bool _showsEvery;
    private int? _picked;
    private int _step;
    private int[] _communities = [1, 2];
    private bool _isBroken = true;
    private bool _isArmed;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    [Inject] private Toasts Toasts { get; set; } = null!;

    [Inject] private IStringLocalizer<App> L { get; set; } = null!;

    private string Username => _typed ?? Me.Name.ToString();

    private User Me => _account.Answers.User;

    protected override void OnInitialized()
    {
        _account = new AccountChanges(new AccountAnswers(Nightjar, MixEnum.Phoenix2), L, Toasts, NullLogger.Instance, TimeProvider.System, InvokeAsync, StateHasChanged);
        _open = Asked ?? Name;
    }

    private Part? Asked => QueryHelpers.ParseQuery(new Uri(Site.Uri).Query).TryGetValue("open", out var open) ? Parts.FirstOrDefault(part => part.Name == open) : null;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        var script = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/account.js");
        _self = DotNetObjectReference.Create(this);
        _isWide = await script.InvokeAsync<bool>("start", _self, PageId, SheetId, ForTheScript(Name), Asked is { } asked ? ForTheScript(asked) : null);
        if (_isWide == false && Asked == null) _open = null;
        _script = script;
        StateHasChanged();
    }

    [JSInvokable]
    public void Turned(bool isWide, bool isOpen)
    {
        _isWide = isWide;
        if (isWide) _open ??= Name;
        else if (!isOpen) _open = null;
        StateHasChanged();
    }

    [JSInvokable]
    public void Closed(int visit)
    {
        if (visit != _visit) return;
        _open = null;
        _account.Leave();
        StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        _account.Dispose();
        _self.Dispose();
        try
        {
            if (_script != null) await _script.InvokeVoidAsync("stop");
        }
        catch (JSDisconnectedException)
        {
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Part<AccountStyles>());
        builder.AddContent(1, AppBar);
        builder.AddContent(2, Element("div", Draw.Box("div class=ac-columns", All(
            Draw.Box("div class=ac-side", All(Element("p", _script == null ? null : Drawn, null, ("style", "margin:0")), Card, List)),
            Draw.Box("div class=ac-stage", Sheet))), null, ("id", PageId), ("class", "ac-page"), ("style", "--shell-appbar-h:64px"), ("data-mix", Palettes.SlugFor(_account.Answers.SiteColors))));
    }

    private static RenderFragment AppBar => Draw.Html($"""
        <header class="sh-bar piu-page" data-mix="phoenix2" style="position:sticky;top:0;z-index:5;height:64px">
          <nav data-panel="own" aria-label="NIGHTJAR"><a data-own><span><span class="piu-face"><img src="{PictureOf(1)}" alt="" width="24" /></span>NIGHTJAR<small>Your page</small></span></a></nav>
          <button type="button" data-panel="face" aria-label="NIGHTJAR"><span class="piu-face"><img src="{PictureOf(1)}" alt="" width="24" /></span></button>
        </header>
        """);

    private RenderFragment? Card => _isWide != false ? null : Press("Change your name", () => OpenAsync(Name), ("data-opens", Name.Name));

    private RenderFragment List => Draw.Box("nav class=ac-list", Element("ul", All(Rows.Select(row => Draw.Part<ListRow>(("Title", row.Title), ("data-row", row.Name), ("data-open", row == _open?.Row ? "" : null),
        ("ChildContent", Draw.Words(row == Name ? Me.Name : row.Title)), ("OnClick", Does(() => OpenAsync(row))))).ToArray()), null, ("class", "piu-list")));

    private RenderFragment Sheet => Draw.Part<Dialog>(("Id", SheetId), ("Title", _open?.Title ?? "Account"), ("Flush", true), ("OnBack", _open?.Under is { } above ? Does(() => OpenAsync(above)) : default(EventCallback)), ("data-led", _open?.Under == null ? null : ""),
        ("ChildContent", _open is { } open ? Element("section", Draw.Part<CascadingValue<AccountChanges>>(("Value", _account), ("ChildContent", Inside(open))), _visit, ("class", "ac-pane"), ("data-open", open.Name)) : null));

    private RenderFragment Inside(Part part) => part.Name switch
    {
        "name" => All(Window("On the leaderboard", Draw.Words(Username)), _touched is { } touched ? Picker(touched) : You),
        "visibility" => All(Tall(16), Window("On the leaderboard", Tall(18)), Draw.Box("div class=ac-cards", Draw.Part<ChoiceCards<bool>>(("Items", new Choice<bool>[] { new(false, "Public"), new(true, "Private") }), ("Value", _goesPrivate), ("ValueChanged", Hears<bool>(now => _goesPrivate = now)))),
            _goesPrivate ? Question("Going private", false, "Make Private", () => _goesPrivate = false) : null),
        "theme" => Window("Every page", Draw.Part<ChoiceCards<MixEnum>>(("Items", new Choice<MixEnum>[] { new(MixEnum.Phoenix2, "Phoenix 2"), new(MixEnum.XX, "XX"), new(MixEnum.Rise, "Rise") }), ("Value", _account.Answers.SiteColors),
            ("ValueChanged", EventCallback.Factory.Create<MixEnum>(this, mix => _account.ChangeAsync(_account.Answers with { PinnedColors = mix }, _ => Task.CompletedTask))))),
        "data" => All([.. new[] { Undo, Delete, Leave, Merge }.Select(each => Press(each.Title, () => OpenAsync(each)))]),
        "undo" => All(Tall(16), Window("What it brought", Tall(10)), _picked is { } picked ? Question($"Import {picked}", true, "Undo this import", () => _picked = null) : null, Every),
        "delete" => All(Element("p", Draw.Words(_isBroken ? "One is broken" : "None is broken"), null, ("class", "ac-lede")), _isBroken ? Press("Remove it", () => _isBroken = false, ("data-for-good", "")) : null,
            Draw.Box("div class=ac-arm", Draw.Part<Checkbox>(("Label", "I want to delete data"), ("Value", _isArmed), ("ValueChanged", Hears<bool>(on => _isArmed = on))))),
        "leave" => All(_communities.Select(each => Element("section", Press($"Hand over {each}", () => _communities = [.. _communities.Where(other => other != each)]), each, ("class", "ac-seat"))).ToArray()),
        "merge" => _step == 2 ? Draw.Words("Merged") : Element("section", All(Element("h3", Draw.Words($"Step {_step + 1}"), null, ("tabindex", "-1"), ("data-starts", "")), Press("Go on", () => _step++)), _step, ("class", "ac-step"), ("data-from-the-top", "")),
        _ => All(Press("Go public", () => OpenAsync(Visibility)), Press("Connect", () => { }, ("Opens", "account-box")), Draw.Part<Dialog>(("Id", "account-box"), ("Title", "Sign in to PIUGAME"), ("ChildContent", Draw.Html("""<input id="in-the-box" aria-label="Username" />"""))))
    };

    private RenderFragment You => Draw.Box("div class=ac-you", All(
        Draw.Box("div class=ac-avatar", All(Press("Change avatar", () => _touched = Worn), Me.AvatarIsPinned ? Press("Back to Auto", () => _account.ChangeAsync(With(Nightjar), _ => Task.CompletedTask), ("data-auto", "")) : null)),
        Draw.Part<TextField>(("Label", "Username"), ("Value", Username), ("ValueChanged", Hears<string>(words => _typed = words)), ("onfocusout", Does(() => WearAsync(Me with { Name = Username }))))));

    private AvatarPicture Worn => AvatarPicture.At(Me.ProfileImage, Avatars)!;

    private RenderFragment Picker(AvatarPicture touched) => Draw.Part<AvatarPicker>(("Avatars", Avatars), ("Worn", Worn), ("Picked", touched), ("PickedChanged", Hears<AvatarPicture>(picked => _touched = picked)),
        ("OnUse", Does(async () =>
        {
            _touched = null;
            await WearAsync(Me with { ProfileImage = touched.Address, AvatarIsPinned = true });
        })), ("OnCancel", Does(() => _touched = null)));

    private RenderFragment Every => Draw.Box("section class=ac-every", All(
        Element("ul", All(Enumerable.Range(1, _showsEvery ? ImportsInAll : ImportsAtFirst).Select(at => Draw.Part<ListRow>(("Title", $"Import {at}"), ("OnClick", Does(() => _picked = at)))).ToArray()), null, ("class", "piu-list")),
        _showsEvery ? null : Press("Show 2 more", () => _showsEvery = true, ("data-more", ImportsAtFirst)), Tall(40)));

    private static RenderFragment Tall(int rems) => Draw.Html($"""<div style="height:{rems}rem"></div>""");

    private static RenderFragment Window(string heading, RenderFragment inside) => Draw.Part<SettingWindow>(("Heading", heading), ("Live", true), ("Follows", true), ("ChildContent", inside));

    private RenderFragment Question(string title, bool isFromTheTop, string yes, Action answer) => Element("section", All(Element("h3", Draw.Words(title), null, ("tabindex", "-1")), Press(yes, answer)), title,
        ("class", "ac-ask"), ("data-from-the-top", isFromTheTop ? "" : null));

    private AccountAnswers With(User me) => _account.Answers with { User = me };

    private async Task WearAsync(User me)
    {
        if (me == Me) return;
        await _account.ChangeAsync(With(me), async answers => await _script!.InvokeVoidAsync("wear", answers.User.Name.ToString(), answers.User.ProfileImage.ToString()));
        _typed = null;
    }

    private async Task OpenAsync(Part part)
    {
        if (part != _open || _isWide == false)
        {
            _visit++;
            _account.Leave();
            _touched = null;
        }

        _open = part;
        StateHasChanged();
        await _script!.InvokeVoidAsync("show", ForTheScript(part));
    }

    private object ForTheScript(Part part) => new { part.Name, Address = $"/Account?open={part.Name}", Row = part.Row.Name, Visit = _visit };

    private static Uri PictureOf(int at) => new($"https://piuimages.arroweclip.se/avatars/{at:000}.png");

    private sealed record Part(string Name, string Title, Part? Under = null)
    {
        public Part Row => Under ?? this;
    }
}
