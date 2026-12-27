using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Discards : ComponentBase, IDisposable
{
    private static readonly Found<Chart>[] Charts = new[] { SampleCharts.Odin, SampleCharts.Cleaner, SampleCharts.Stager }.Select(chart => new Found<Chart>(chart, FoundKind.Chart, chart.Song.Name)).ToArray();

    private Timer? _timer;
    private int _ticks;
    private Chart? _chart = SampleCharts.Odin;
    private Chart? _other;
    private int? _cards = 7;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:4rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page", Draw.Words($"{_chart?.Song.Name}, {_other?.Song.Name ?? "none"}, {_cards}")))));
        builder.AddContent(1, Draw.Part<Button>(("id", "open-draw"), ("Opens", "draw"), ("ChildContent", Draw.Words("Draw"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "draw"), ("Title", "A draw"), ("Closes", CloseRule.AskFirst), ("Ask", "Discard this draw?"), ("ChildContent", Draw.All(
            Search("chart", _chart, chart => _chart = chart), Search("other", _other, chart => _other = chart),
            Draw.Part<NumberField<int>>(("Label", "Cards"), ("id", "cards"), ("Min", 1), ("Max", 30), ("Value", _cards), ("ValueChanged", EventCallback.Factory.Create<int?>(this, cards => _cards = cards)))))));
    }

    private RenderFragment Search(string id, Chart? value, Action<Chart?> pick) => Draw.Part<SearchPicker<Chart>>(("Label", id), ("id", id), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<Chart>>>>)((words, _) => Task.FromResult(Closest.Among(Charts, words)))),
        ("Value", value), ("Recent", Charts), ("ValueChanged", EventCallback.Factory.Create(this, pick)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
