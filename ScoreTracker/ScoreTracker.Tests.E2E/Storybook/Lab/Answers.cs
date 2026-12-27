using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Answers : ComponentBase, IDisposable
{
    public const string Link = "https://example.com/odin";

    private static readonly string[] Everyone = ["TWISTR", "BRACKETS", "Rocío"];
    private static readonly string[] Sets = ["Warm-up", "Doubles", "Finals"];

    private readonly List<string> _members = ["Luzia", "Haneul", "Mateo", "Kiri"];
    private readonly List<string> _banned = [];
    private Timer? _timer;
    private int _ticks;
    private int _saved;
    private int _tries;
    private int _turn;
    private bool _isFull;
    private bool _isEditing;
    private bool _goesFirst;
    private int _begun;
    private string[] _rivals = Everyone;
    private string[] _sets = Sets;
    private string _typed = "";
    private string _token = "";
    private Action? _takeAway;

    [SupplyParameterFromQuery(Name = "moment")]
    public string? WaitsFor { get; set; }

    [Inject]
    private Toasts Toasts { get; set; } = null!;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p id=told style=height:3rem;overflow:hidden;margin:0", Draw.All(Told("ticks", _ticks), Told("saved", _saved), Told("banned", string.Join(", ", _banned)), Told("rivals", string.Join(", ", _rivals)), Told("typed", _typed), Told("begun", _begun), Told("letters", _token.Length))));
        builder.AddContent(1, Draw.Box("div class=piu-actions", Draw.All(Press("say", "Say it", () => Toasts.Say("The draw is on Discord")), Press("fail", "Fail", () => Toasts.Fail("Couldn’t save the draw.", Save)),
            Press("go", "Go", () => Toasts.Go("Import finished.", "See them", "/Lab/Rows")), Press("save", "Save", () => _saved++, ("Kind", Kind.Primary)), Press("break", "Break", () => throw new InvalidOperationException()),
            Press("full", "Full screen", () => _isFull = true), Press("edit", "Edit", () => _isEditing = true), Press("undo", "Delete a set", DeleteASet), Press("later", "Say it later", SayItLaterAsync), Press("goes-first", "The row goes first", () => _goesFirst = true),
            Press("pull", "Switch three off", () => _takeAway = Toasts.Undo("Switched off one", count => $"Switched off {count}", 3, () => Task.FromResult<string?>(null))), Press("take-away", "Switch them on again", () => _takeAway?.Invoke()),
            Opens("box"), Opens("asks"), Opens("words"))));
        builder.AddContent(2, Draw.Box("div class=piu-actions", Draw.All(Everyone.Select(rival => Press($"remove-{rival}", $"Remove {rival}", () => Remove(rival))).ToArray())));
        builder.OpenElement(3, "input");
        builder.AddMultipleAttributes(4, new Dictionary<string, object> { ["id"] = "words-typed", ["aria-label"] = "Words" });
        builder.AddAttribute(5, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, e => _typed = $"{e.Value}"));
        builder.CloseElement();

        builder.OpenElement(6, "ul");
        builder.AddAttribute(7, "id", "members");
        builder.AddAttribute(8, "class", "piu-list");
        foreach (var member in _members)
        {
            builder.OpenComponent<ListRow>(9);
            builder.SetKey(member);
            builder.AddComponentParameter(10, "Title", member);
            builder.AddComponentParameter(11, "Actions", Asks($"Ban {member} from Bay Area Pump?", $"Ban {member}", "Ban", () => BanAsync(member)));
            builder.CloseComponent();
        }

        builder.CloseElement();
        builder.AddContent(12, Draw.Box("div class=piu-actions", Draw.All(Asks($"Delete number {_turn}?", "Delete it", "Delete", () => _tries++), Press("turn", "Another one", () => _turn++))));
        builder.AddContent(13, Draw.Part<Menu>(("Label", "Your comment"), ("ChildContent", Draw.All(
            Draw.Part<MenuItem>(("Opens", "delete-comment"), ("ChildContent", Draw.Words("Delete"))), Draw.Part<MenuItem>(("Copies", Link), ("Said", "Link copied"), ("ChildContent", Draw.Words("Copy link"))),
            Draw.Part<MenuItem>(("OnClick", EventCallback.Factory.Create(this, () => _saved++)), ("ChildContent", Draw.Words("Pin")))))));
        builder.AddContent(14, Draw.Box("div class=piu-row", Asks("Delete this comment?", "Delete comment", null, (Action)(() => throw new TimeoutException()), ("id", "delete-comment"))));

        builder.AddContent(15, Draw.Box("div class=piu-actions", Draw.All(Copies("copy"), Copies("copy-long", ("Said", "It’s on your clipboard now")), Copies("copy-icon", ("IconOnly", true)),
            Draw.Part<ShareButton>(("Label", "Share"), ("Href", "/Charts/phoenix-2/odin/d23"), ("Title", "Odin D23"), ("id", "share")))));
        builder.AddContent(16, Draw.Part<CodeBlock>(("Text", Link), ("Label", "The address"), ("id", "code")));
        builder.AddContent(17, Draw.Part<PatienceCard>(("Title", "Working out your peers"), ("id", "wait")));
        builder.AddContent(18, Draw.Part<OwnScore>(("Chart", SampleCharts.Odin), ("Score", new ScoreEntry(982_276)), ("Mix", MixEnum.Phoenix2), ("Standing", SampleStandings.Odin), ("id", "own")));

        builder.AddContent(19, _sets.Length > 0 ? SavedSets : Draw.Part<EmptyState>(("Words", "No saved sets.")));
        builder.AddContent(20, Draw.Part<TextField>(("Label", "A token"), ("InputType", TextType.Secret), ("id", "token"), ("Value", _token), ("ValueChanged", EventCallback.Factory.Create<string>(this, token => _token = token))));
        builder.AddMarkupContent(21, """<input id="password" type="password" autocomplete="current-password" aria-label="A password" />""");
        if (_isEditing)
            builder.AddContent(22, Draw.Part<Dialog>(("Id", "edits"), ("Title", "edits"), ("Open", true), ("OpenChanged", EventCallback.Factory.Create<bool>(this, on => _isEditing = on)), ("ChildContent", Press("undo-editing", "Delete a set", DeleteASet)),
                ("Foot", Draw.All(Asks("Discard this draw?", "Discard it", "Discard", () => _isEditing = false, ("Note", "Nobody else has seen it, and the five charts in it are gone for good.")), Press("save-edits", "Save and close", SaveAndCloseAsync, ("Kind", Kind.Primary))))));

        builder.AddContent(23, Dialog("box", Draw.All(Press("undo-inside", "Delete a set", DeleteASet), Opens("inner"), Opens("next"), Dialog("inner", Press("undo-deeper", "Delete a set in there", DeleteASet)))));
        builder.AddContent(24, Dialog("next", Press("undo-next", "Delete a set here", DeleteASet)));
        builder.AddContent(25, Dialog("asks", Asks("Leave Bay Area Pump?", "Leave it", "Leave", () => _tries++)));
        builder.AddContent(26, Draw.Part<Dialog>(("Id", "words"), ("Title", "words"), ("Closes", CloseRule.AskFirst), ("ChildContent", Draw.All(Draw.Html("""<textarea id="comment" aria-label="A comment"></textarea>"""), Press("post", "Post", () => _saved++, ("Kind", Kind.Primary)), Press("undo-typed", "Delete a set beside it", DeleteASet)))));
        builder.AddMarkupContent(27, """<div style="height:60rem"></div>""");
        builder.AddContent(28, Draw.Part<Dock>(("Main", Press("dock-save", "Save from the dock", () => _saved++, ("Kind", Kind.Primary))), ("Focus", _isFull), ("FocusChanged", EventCallback.Factory.Create<bool>(this, on => _isFull = on)), ("id", "dock")));
    }

    private RenderFragment SavedSets => builder =>
    {
        builder.OpenElement(0, "ul");
        builder.AddAttribute(1, "id", "sets");
        builder.AddAttribute(2, "class", "piu-list");
        foreach (var set in _sets)
        {
            builder.OpenComponent<ListRow>(3);
            builder.SetKey(set);
            builder.AddComponentParameter(4, "Title", set);
            builder.AddComponentParameter(5, "Actions", Press($"delete-{set}", $"Delete {set}", () => DeleteAsync(set)));
            builder.CloseComponent();
        }

        builder.CloseElement();
    };

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private void Remove(string rival)
    {
        _rivals = [.. _rivals.Where(each => each != rival)];
        Toasts.Undo($"Removed {rival} from your rivals", count => $"Removed {count} rivals", () => PutBack(rival), $"{rival} is your rival again");
    }

    private Task PutBack(string rival)
    {
        _rivals = [.. Everyone.Where(each => each == rival || _rivals.Contains(each))];
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task BanAsync(string member) => InItsMomentAsync(() =>
    {
        _members.Remove(member);
        _banned.Add(member);
    });

    private async Task DeleteAsync(string set)
    {
        _sets = [.. _sets.Where(each => each != set)];
        if (_goesFirst) await Task.Delay(1);
        Toasts.Undo($"Deleted {set}", () => PutBackAsync(set), $"{set} is back");
    }

    private Task PutBackAsync(string set)
    {
        _sets = [.. Sets.Where(each => each == set || _sets.Contains(each))];
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task SayItLaterAsync() => InItsMomentAsync(() =>
    {
        Toasts.Go("Import finished.", "See them", "/Lab/Rows");
        DeleteASet();
    });

    private Task SaveAndCloseAsync() => InItsMomentAsync(() => _isEditing = false);

    private void DeleteASet() => Toasts.Undo("Deleted a set", Save, "The set is back");

    private Task Save() => InItsMomentAsync(() => _saved++);

    private async Task InItsMomentAsync(Action work)
    {
        _begun++;
        StateHasChanged();
        var moment = Moment.Of(WaitsFor);
        await moment.Comes;
        work();
        StateHasChanged();
        moment.Passes();
    }

    private static RenderFragment Told(string id, object words) => Draw.Box($"b id={id}", Draw.Words(words));

    private static RenderFragment Opens(string dialog) => Draw.Part<Button>(("Opens", dialog), ("id", $"open-{dialog}"), ("ChildContent", Draw.Words($"Open {dialog}")));

    private static RenderFragment Copies(string id, params (string Setting, object? Value)[] more) => Draw.Part<CopyButton>([("Label", "Copy link"), ("Text", Link), ("id", id), .. more]);

    private static RenderFragment Dialog(string id, RenderFragment inside) => Draw.Part<Dialog>(("Id", id), ("Title", id), ("ChildContent", inside));

    private RenderFragment Press(string id, string words, Action does, params (string Setting, object? Value)[] more) =>
        Draw.Part<Button>([("id", id), ("OnClick", EventCallback.Factory.Create(this, does)), ("ChildContent", Draw.Words(words)), .. more]);

    private RenderFragment Press(string id, string words, Func<Task> does, params (string Setting, object? Value)[] more) =>
        Draw.Part<Button>([("id", id), ("OnClick", EventCallback.Factory.Create(this, does)), ("ChildContent", Draw.Words(words)), .. more]);

    private RenderFragment Asks(string question, string yes, string? word, Func<Task> does, params (string Setting, object? Value)[] more) =>
        Draw.Part<ConfirmButton>([("Question", question), ("Yes", yes), ("OnConfirm", EventCallback.Factory.Create(this, does)), ("ChildContent", word == null ? null : Draw.Words(word)), .. more]);

    private RenderFragment Asks(string question, string yes, string? word, Action does, params (string Setting, object? Value)[] more) =>
        Asks(question, yes, word, () =>
        {
            does();
            return Task.CompletedTask;
        }, more);
}
