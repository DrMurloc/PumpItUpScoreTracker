using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Decks : ComponentBase, IDisposable
{
    private readonly List<string> _heard = [];

    private Timer? _timer;
    private int _ticks;
    private string _open = SampleWeek.Open;

    [SupplyParameterFromQuery]
    public string? Of { get; set; }

    private IReadOnlyList<DeckKey> Keys => Of == "rivals" ? SampleWeek.KeysOfRivals : SampleWeek.Keys;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div class=in", Draw.All(
            Draw.Box("div style=height:2rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Html(" "), Draw.Box("b id=heard", Draw.Words(string.Join(" ", _heard))))),
            Draw.Part<Button>(("id", "elsewhere"), ("ChildContent", Draw.Words("Open D16")), ("OnClick", EventCallback.Factory.Create(this, () => _open = "d16"))),
            Draw.Box("div id=ladder style=width:21rem", Draw.Part<WeekDeck>([.. Given, ("Mix", MixEnum.Phoenix2), ("Size", DeckSize.Ladder)])),
            Draw.Box("div id=line", Draw.Part<ActivityLine>(Given)),
            Draw.Box("div id=reel", Draw.Part<WeekDeck>([.. Given, ("Mix", MixEnum.Phoenix2)])),
            Draw.Box("div id=boards", Draw.Part<SwipeBoards>([.. Given, ("ChildContent", (RenderFragment<DeckKey>)Board)])))));
    }

    private (string, object?)[] Given => [("Deck", "week"), ("Keys", Keys), ("Open", _open), ("OpenChanged", EventCallback.Factory.Create<string>(this, Go))];

    private static RenderFragment Board(DeckKey key) => builder =>
    {
        builder.AddContent(0, Draw.Box("div style=height:60rem;background:#234", Draw.All(Draw.Html($"<h2>{key.Id}</h2>"), Draw.Part<Button>(("ChildContent", Draw.Words($"Record on {key.Id}"))))));
    };

    private void Go(string open)
    {
        _heard.Add(open);
        _open = open;
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
