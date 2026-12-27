using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Graphs : ComponentBase, IDisposable
{
    private const int Rows = 40;

    private static readonly Axis Weeks = new() { Days = Enumerable.Range(0, 7).Select(week => new DateOnly(2026, 9, 2).AddDays(week * 7)).ToArray(), Name = "Week" };
    private static readonly double?[] Yours = [17_340, 17_362, 17_362, 17_441, null, 17_505, 17_737];
    private static readonly double?[] Theirs = [17_600, 17_610, 17_620, 17_630, 17_640, 17_650, 17_660];
    private static readonly string[] Players = ["Luzia", "HOLDTIGHT", "BRACKETS", "NIGHTJAR", "Marisol"];
    private static readonly GraphKey[] BothOn = [new(Mark.Line, "You") { On = true }, new(Mark.Dashed, "TWISTR") { On = true }];

    private Timer? _timer;
    private int _ticks;
    private int _more;
    private string _picked = "";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=display:flex;gap:1rem;height:2.5rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Press("more", () => _more += 100), Draw.Box("b id=picked", Draw.Words(_picked)))));
        builder.AddContent(1, Draw.Box("div id=weeks", Card("PUMBILITY", BothOn, Draw.Part<LineGraph>(("Label", "PUMBILITY, by week"), ("XAxis", Weeks), ("YAxis", new Axis(17_200, 18_200)),
            ("Series", new GraphLine[] { new("You", Yours.Select(point => point + _more).ToArray()), new("TWISTR", Theirs, LineLook.Dashed, "mix-ink-muted") })))));
        builder.AddContent(2, Draw.Box("div id=players", Card("Played this week", [], Draw.Part<BarGraph>(("Label", "Charts played this week"), ("BarHead", "Player"), ("YAxis", new Axis { Name = "Charts" }), ("Horizontal", true),
            ("Bars", Players.Select((player, at) => new GraphBar(player, 60 - at * 10)).ToArray())))));
        builder.AddContent(3, Draw.Box("div id=pick", Card("By level", [], Draw.Part<BarGraph>(("Label", "Your top 50, by level"), ("BarHead", "Level"), ("YAxis", new Axis { Name = "Charts" }), ("OnPick", EventCallback.Factory.Create<string>(this, level => _picked = level)),
            ("Bars", new[] { 9, 21, 12, 6 }.Select((charts, at) => new GraphBar($"{20 + at}", charts) { Name = $"Level {20 + at}", Picked = _picked == $"{20 + at}" }).ToArray())))));
        builder.AddContent(4, Draw.Box("div id=worth", Draw.Part<Table<int>>(("Label", "Worth"), ("Items", new[] { 23, 22, 21 }), ("FindsEqual", "the closest one"), ("Columns", (Column<int>[])
            [new("Level", level => $"S{level}"), .. new[] { "SSS+", "SSS", "SS" }.Select((grade, at) => new Column<int>(grade, level => Worth(level, at).ToString("N0")) { Number = true, Step = _ => 3, Exact = level => Worth(level, at) })]))));
        builder.AddContent(5, Draw.Box("div id=own style=--own:12rem", Draw.Part<Table<int>>(("Label", "Forty charts"), ("Items", Enumerable.Range(1, Rows).ToArray()), ("OwnScroll", true), ("RowHref", (Func<int, string>)(_ => "/Lab/Rows")), ("Columns", new Column<int>[]
        {
            new("Chart", place => $"Chart {place}") { SortKey = place => place }, new("Score", place => 900_000 + place * 1_000) { Number = true, SortKey = place => place }, new("Length", place => place % 10 == 0 ? null : $"{place % 10}:07") { Number = true, SortKey = place => place % 10 == 0 ? null : place % 10 }
        }))));
        builder.AddContent(6, Draw.Box("div id=narrow style=width:620px", Draw.Part<Table<int>>(("Label", "Played"), ("Items", new[] { 1, 2, 3 }), ("Columns", new Column<int>[]
        {
            new("Chart", place => $"Pneumonoultramicroscopicsilicovolcanoconiosis {place}"), new("Score", _ => 1_000_000) { Number = true }, new("PUMBILITY", _ => "21,102.77") { Number = true }, new("Length", _ => "14:22") { Number = true, Drop = 2 },
            new("Played", _ => "28 Sep") { Number = true, Drop = 3 }, new("Artist", _ => "Kagamine Len/GUMI") { Drop = 1 }
        }))));
        builder.AddMarkupContent(7, "<div style=\"height:60rem\"></div>");
    }

    private double Worth(int level, int grade) => level * 8 - grade * 5 + _more / 10.0 + .4;

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private static RenderFragment Card(string title, IReadOnlyList<GraphKey> keys, RenderFragment graph) =>
        Draw.Part<GraphCard>(("Title", title), ("Answer", "What it says."), ("Help", (HelpText)"How to read it."), ("Keys", keys), ("ChildContent", graph));

    private RenderFragment Press(string id, Action what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(id)));
}
