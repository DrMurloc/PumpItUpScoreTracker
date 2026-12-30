using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Discards : LabPart
{
    private static readonly Found<Chart>[] Charts = new[] { SampleCharts.Odin, SampleCharts.Cleaner, SampleCharts.Stager }.Select(chart => new Found<Chart>(chart, FoundKind.Chart, chart.Song.Name)).ToArray();

    private Chart? _chart = SampleCharts.Odin;
    private Chart? _other;
    private int? _cards = 7;
    private NumberSpan _speeds = new(20, 60);
    private IReadOnlySet<string> _types = new HashSet<string> { "Remix" };
    private string _comment = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:4rem;overflow:hidden", Draw.All(Drawn, Draw.Box("p id=page", Draw.Words($"{_chart?.Song.Name}, {_other?.Song.Name ?? "none"}, {_cards}, {_speeds.From} to {_speeds.To}, {string.Join(" ", _types)}, [{_comment}]")))));
        builder.AddContent(1, Draw.Part<Button>(("id", "open-draw"), ("Opens", "draw"), ("ChildContent", Draw.Words("Draw"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "draw"), ("Title", "A draw"), ("Closes", CloseRule.AskFirst), ("Ask", "Discard this draw?"), ("ChildContent", Draw.All(
            Search("chart", _chart, chart => _chart = chart), Search("other", _other, chart => _other = chart),
            Draw.Part<NumberField<int>>(("Label", "Cards"), ("id", "cards"), ("Min", 1), ("Max", 30), ("Value", _cards), ("ValueChanged", EventCallback.Factory.Create<int?>(this, cards => _cards = cards))),
            Draw.Part<RangeSlider>(("Label", "Speeds"), ("id", "speeds"), ("Min", 0.0), ("Max", 100.0), ("Step", 5.0), ("Value", _speeds), ("ValueChanged", EventCallback.Factory.Create<NumberSpan>(this, speeds => _speeds = speeds))),
            Draw.Part<ChoiceChips<string>>(("Label", "Types"), ("id", "types"), ("Items", new Choice<string>[] { new("Arcade", "Arcade"), new("Remix", "Remix") }), ("Values", _types), ("OneStays", true), ("ValuesChanged", EventCallback.Factory.Create<IReadOnlySet<string>>(this, types => _types = types))),
            Draw.Part<TextField>(("Label", "Comment"), ("id", "comment"), ("Lines", 3), ("Value", _comment), ("ValueChanged", EventCallback.Factory.Create<string>(this, comment => _comment = comment)))))));
        builder.AddContent(3, Draw.Part<Button>(("id", "write"), ("OnClick", EventCallback.Factory.Create(this, () => _comment = "the other chart's")), ("ChildContent", Draw.Words("Write there"))));
    }

    private RenderFragment Search(string id, Chart? value, Action<Chart?> pick) => Draw.Part<SearchPicker<Chart>>(("Label", id), ("id", id), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<Chart>>>>)((words, _) => Task.FromResult(Closest.Among(Charts, words)))),
        ("Value", value), ("Recent", Charts), ("ValueChanged", EventCallback.Factory.Create(this, pick)));
}
