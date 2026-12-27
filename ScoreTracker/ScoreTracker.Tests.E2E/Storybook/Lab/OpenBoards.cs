using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class OpenBoards : ComponentBase, IDisposable
{
    private static readonly Column<WeekEntry>[] Columns =
    [
        new("When", entry => Draw.Part<Time>(("At", entry.At), ("As", TimeStyle.InWeek))) { Drop = 2, Brief = "{0}", Quiet = true }, new("Score", entry => Draw.Part<Score>(("Value", entry.Score), ("Mix", entry.Mix)))
    ];

    private static readonly PlayerGroups Everybody = new([new PlayerGroup("everyone", "Everyone")], "everyone");

    private readonly List<string> _heard = [];

    private Timer? _timer;
    private int _ticks;
    private string _open = "combined";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div class=in", Draw.All(
            Draw.Box("div style=height:2rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Html(" "), Draw.Box("b id=heard", Draw.Words(string.Join(" ", _heard))))),
            Draw.Box("div id=docked", Draw.Part<MonthDeck>(Given)), Draw.Box("div id=beside", Draw.Part<MonthDeck>([.. Given, ("Size", Size.Large)])),
            Draw.Box("div id=board", Draw.Part<OpenBoard>(("Chart", SampleOpenBoard.Chart), ("Groups", Everybody), ("Eyebrow", "12 players"), ("Actions", Draw.Part<Button>(("Size", Size.Small), ("ChildContent", Draw.Words("Record")))),
                ("ChildContent", Draw.Part<Board<WeekEntry>>(("Rows", SampleOpenBoard.Week), ("Columns", Columns), ("Top", 3), ("Count", SampleOpenBoard.Week.Count), ("UnderYou", Draw.Words("3,311 to #5")))),
                ("Foot", Draw.All(Turn("Show all 12", Everybody.Only(["everyone"], [])), Turn("Show the first 3", Everybody.Only([], ["everyone"])),
                    Draw.Part<EarlierScores>(("Scores", SampleOpenBoard.Before), ("Mix", MixEnum.Phoenix2), ("Title", "Best scores from before")))))),
            Draw.Box("ul id=news style=margin:0;padding:0;list-style:none", Draw.Part<NewsRow>(("Player", SamplePlayers.Twistr with { Href = "/Player/7" }), ("At", SampleOpenBoard.Week[1].At), ("Entries", new[] { new NewsEntry(SampleOpenBoard.Chart, SampleOpenBoard.Week[1].Score, "/Lab/Rows") { Place = 2, Of = 12 } }))))));
    }

    private static RenderFragment Turn(string words, IReadOnlyDictionary<string, object> whose) => Draw.Part<Button>([.. whose.Select(mark => (mark.Key, (object?)mark.Value)), ("data-rows", ""), ("ChildContent", Draw.Words(words))]);

    private (string, object?)[] Given => [("Deck", "month"), ("Boards", SampleOpenBoard.Month), ("Open", _open), ("OpenChanged", EventCallback.Factory.Create<string>(this, Go))];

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
