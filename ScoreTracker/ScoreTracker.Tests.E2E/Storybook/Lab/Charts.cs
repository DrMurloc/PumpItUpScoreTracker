using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Charts : ComponentBase, IDisposable
{
    private static readonly Column<ChartItem>[] Columns =
    [
        new("Length", item => item.Chart.Song.Duration.ToString(@"m\:ss")) { Number = true, SortKey = item => item.Chart.Song.Duration }, new("Artist", item => item.Chart.Song.Artist) { Drop = 1 }, new("BPM", _ => "170") { Number = true, Drop = 2 }
    ];

    private static readonly SampleScore[] Forty = SampleScores.All.Take(40).ToArray();

    private readonly HashSet<string> _toDo = [];

    private Timer? _timer;
    private int _ticks;
    private UiDensity _density;
    private bool _isStrongGone;
    private IReadOnlySet<string> _shown = new HashSet<string> { "Length", "Artist", "BPM" };

    [SupplyParameterFromQuery]
    public string? Weeks { get; set; }

    [SupplyParameterFromQuery]
    public string? Pane { get; set; }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=position:sticky;top:0;z-index:9;display:flex;height:3rem;overflow:hidden;background:var(--mix-bg)", Draw.All(
            Draw.Box("b id=ticks", Draw.Words(_ticks)), Press("Comfortable", () => _density = UiDensity.Comfortable), Press("Compact", () => _density = UiDensity.Compact), Press("Table", () => _density = UiDensity.Table),
            Press("Gone", () => _isStrongGone = true),
            Draw.Part<ColumnPicker<ChartItem>>(("Columns", Columns), ("Shown", _shown), ("ShownChanged", EventCallback.Factory.Create<IReadOnlySet<string>>(this, shown => _shown = shown)), ("RememberAs", "lab-columns")))));
        var all = Forty.Select(Item).ToArray();
        ChartGroup[]? weeks = Weeks == null ? null : [new("Week of 19 Oct", all[..20]) { Folds = false }, new("Week of 12 Oct", [.. all[20..30], .. all[..10]]) { Folds = false }, new("Week of 5 Oct", all[30..]) { Folds = false }];
        builder.AddContent(1, Draw.Box(Pane == null ? "div id=all" : "div id=all style=height:18rem;margin-top:26rem;overflow:auto", Draw.Part<ChartList>(("Items", all), ("Groups", weeks), ("Density", _density), ("Columns", Columns), ("Shown", _shown), ("Empty", "No charts"),
            ("OnToDo", EventCallback.Factory.Create<ChartItem>(this, item => _ = _toDo.Remove(Name(item.Chart)) || _toDo.Add(Name(item.Chart)))))));
        ChartGroup[] tiers = [new("Strong", [Item(Forty[0])]) { RememberAs = "lab-strong" }, new("Solid", [Item(Forty[1])]) { RememberAs = "lab-solid" }];
        builder.AddContent(2, Draw.Box("div id=tiers", Draw.Part<ChartList>(("Groups", _isStrongGone ? tiers[1..] : tiers), ("Density", UiDensity.Compact), ("Empty", "No charts"))));
        builder.AddContent(3, Draw.Box("div id=five", Draw.Box("div class=piu-tiles", Draw.All(new[] { ChartState.ToDo, ChartState.Top50, ChartState.Passed, ChartState.PassedElsewhere, ChartState.Played }
            .Select(state => Draw.Part<ChartTile>(("Item", Item(Forty[3]) with { Yours = [state] }))).ToArray()))));
        builder.AddContent(4, Draw.Box("div id=badges style=width:9.25rem", Draw.Part<ChartCard>(("Item", Item(Forty[4]) with
        {
            Note = "1:53 long", Skills = [new("Bracket Drills", SkillKind.Brackets) { Core = true }, new("Mid-6 Doubles", SkillKind.DoublesTech), new("Difficulty Spike", SkillKind.None), new("Footswitches", SkillKind.Tech), new("Stamina", SkillKind.StaminaAndRuns), new("Far Twists", SkillKind.Twists)]
        }))));
        builder.AddMarkupContent(5, "<div style=\"height:60rem\"></div>");
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private ChartItem Item(SampleScore score)
    {
        var item = score.In(MixEnum.Phoenix2);
        return _toDo.Contains(score.Name) ? item with { Yours = [ChartState.ToDo, .. item.Yours] } : item;
    }

    private static string Name(Chart chart) => $"{chart.Song.Name} {chart.DifficultyString}";

    private RenderFragment Press(string id, Action what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(id)));
}
