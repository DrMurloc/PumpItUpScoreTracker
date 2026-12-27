using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Deletions : ComponentBase, IDisposable
{
    private static readonly TimeSpan CountingTakes = TimeSpan.FromMilliseconds(500);
    private static readonly Found<string>[] Artists = new[] { "USAO", "Doin", "DASU" }.Select(name => new Found<string>(name, FoundKind.Plain, name)).ToArray();

    private readonly HashSet<string> _picked = ["XX"];

    private Timer? _timer;
    private int _ticks;
    private int _deleted;
    private string[] _goes = ["XX scores"];
    private string? _artist = "USAO";
    private IReadOnlySet<string> _more = new HashSet<string> { "Doin" };
    private string[] _plays = ["USAO", "Doin"];
    private string _deletedPlays = "nothing";
    private bool _isGone;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:4rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page", Draw.Words($"{string.Join(" and ", _goes)}, deleted {_deleted}")))));
        if (_isGone) builder.AddContent(1, Draw.Part<Notice>(("Title", "They’re gone"), ("Live", true), ("id", "gone")));
        else builder.AddContent(2, Draw.Part<DangerForm>(("id", "scores"), ("Title", "Delete scores"), ("Loses", _goes), ("Agree", "I know they can’t come back."), ("Yes", "Delete them"), ("OnConfirm", EventCallback.Factory.Create(this, Delete)), ("ChildContent", Draw.All(Mix("XX"), Mix("Phoenix")))));
        builder.AddContent(3, Draw.Part<DangerForm>(("id", "account"), ("Title", "Delete your account"), ("Loses", new[] { "Everything" }), ("Agree", "I know it’s gone for good."), ("TypeToAgree", "NIGHTJAR"), ("Yes", "Delete my account"), ("OnConfirm", EventCallback.Factory.Create(this, () => _deleted += 100))));
        builder.AddContent(4, Draw.Part<DangerForm>(("id", "plays"), ("Title", "Delete plays"), ("Loses", _plays), ("Agree", "I know they’re gone."), ("Yes", "Delete the plays"), ("OnConfirm", EventCallback.Factory.Create(this, () => _deletedPlays = Picked)), ("ChildContent", Draw.All(
            Search("artist", ("Value", _artist), ("ValueChanged", EventCallback.Factory.Create<string?>(this, artist => CountAsync(() => _artist = artist)))),
            Search("more", ("Values", _more), ("ValuesChanged", EventCallback.Factory.Create<IReadOnlySet<string>>(this, more => CountAsync(() => _more = more))))))));
        builder.AddContent(5, Draw.Box("p id=page-plays", Draw.Words($"picked {Picked}, deleted {_deletedPlays}")));
    }

    private string Picked => string.Join(" and ", _more.Order().Prepend(_artist));

    private static RenderFragment Search(string id, params (string Name, object? Value)[] more) => Draw.Part<SearchPicker<string>>(
        [("Label", id), ("id", id), ("Recent", Artists), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>>)((words, _) => Task.FromResult(Closest.Among(Artists, words)))), .. more]);

    private async Task CountAsync(Action pick)
    {
        pick();
        await Task.Delay(CountingTakes);
        _plays = [_artist ?? "nobody", .. _more];
    }

    private RenderFragment Mix(string mix) => Draw.Part<Checkbox>(("Label", mix), ("id", mix), ("Value", _picked.Contains(mix)), ("ValueChanged", EventCallback.Factory.Create<bool>(this, on => PickAsync(mix, on))));

    private async Task PickAsync(string mix, bool on)
    {
        _ = on ? _picked.Add(mix) : _picked.Remove(mix);
        await Task.Delay(CountingTakes);
        _goes = _picked.Order().Select(each => $"{each} scores").ToArray();
    }

    private void Delete() => (_deleted, _isGone) = (_deleted + 1, true);

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
