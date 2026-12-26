using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Forms : ComponentBase, IDisposable
{
    private static readonly TimeSpan TakesLong = TimeSpan.FromMilliseconds(600);

    private Timer? _timer;
    private int _ticks;
    private int _saves;
    private bool _fails;
    private (string Name, int? Cards, int? Best, bool IsPublic) _saved = ("Score Bot", 7, 3, true);
    private (string Name, int? Cards, int? Best, bool IsPublic) _form = ("Score Bot", 7, 3, true);

    [Inject]
    private NavigationManager Site { get; set; } = null!;

    private int Changes => (_form.Name == _saved.Name ? 0 : 1) + (_form.Cards == _saved.Cards ? 0 : 1) + (_form.Best == _saved.Best ? 0 : 1) + (_form.IsPublic == _saved.IsPublic ? 0 : 1);

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Draw.Part<PageFrame>(("ChildContent", (RenderFragment)Fill), ("Foot", Draw.Part<SaveBar>(("Changes", Changes), ("Problems", _form.Name.Length == 0 ? 1 : 0), ("OnSave", EventCallback.Factory.Create(this, SaveAsync)), ("OnUndo", EventCallback.Factory.Create(this, () => _form = _saved)), ("id", "bar")))));

    private void Fill(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page-form", Draw.Words($"{_form.Name}, {_form.Cards}, {_form.Best}, {_form.IsPublic}")), Draw.Box("p id=page-saved", Draw.Words($"{_saved.Name}, {_saved.Cards}, {_saved.IsPublic}, saved {_saves}")))));
        builder.AddContent(1, Draw.Part<TextField>(("Label", "Name"), ("id", "name"), ("Value", _form.Name), ("Error", _form.Name.Length == 0 ? "Give the tool a name." : null), ("ValueChanged", EventCallback.Factory.Create<string>(this, name => _form.Name = name))));
        builder.AddContent(2, Draw.Part<NumberField<int>>(("Label", "Cards per draw"), ("id", "cards"), ("Min", 1), ("Max", 30), ("Value", _form.Cards), ("ValueChanged", EventCallback.Factory.Create<int?>(this, cards => _form.Cards = cards))));
        builder.AddContent(9, Draw.Part<Field>(("Label", "Each month"), ("id", "month"), ("ChildContent", Draw.All(Draw.Words("The best "), Draw.Part<NumberField<int>>(("Label", "How many of the best"), ("Inline", true), ("Min", 1), ("Max", 9), ("Value", _form.Best), ("ValueChanged", EventCallback.Factory.Create<int?>(this, best => _form.Best = best))), Draw.Words(" of them count.")))));
        builder.AddContent(3, Draw.Box("div id=public", Draw.Part<Switch>(("Label", "Public"), ("Value", _form.IsPublic), ("ValueChanged", EventCallback.Factory.Create<bool>(this, isPublic => _form.IsPublic = isPublic)))));
        builder.AddMarkupContent(4, """<p><a id="away" href="/Lab/Plain">Another page</a> <a id="down" href="/Lab/LiveForms#own">Down there</a></p>""");
        builder.AddContent(5, Draw.Box("div class=piu-actions", Draw.All(Draw.Part<Button>(("id", "go"), ("ChildContent", Draw.Words("Go")), ("OnClick", EventCallback.Factory.Create(this, () => Site.NavigateTo("/Lab/Plain")))),
            Draw.Part<Button>(("id", "fail"), ("ChildContent", Draw.Words("The next save fails")), ("OnClick", EventCallback.Factory.Create(this, () => _fails = true))), Draw.Part<Button>(("id", "open-more"), ("Opens", "more"), ("ChildContent", Draw.Words("More"))))));
        builder.AddContent(6, Draw.Part<Dialog>(("Id", "more"), ("Title", "More"), ("ChildContent", Draw.Html("""<p>A chart you know: <a id="inside" href="/Lab/Plain">Odin</a></p>"""))));
        builder.AddMarkupContent(7, """<p style="height:60rem"></p><p id="own">The end</p>""");
        builder.AddContent(8, Draw.Part<TextField>(("Label", "Notes at the end"), ("id", "end")));
    }

    private async Task SaveAsync()
    {
        var form = _form;
        await Task.Delay(TakesLong);
        if (_fails)
        {
            _fails = false;
            throw new TimeoutException();
        }

        _saves++;
        _saved = form;
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
