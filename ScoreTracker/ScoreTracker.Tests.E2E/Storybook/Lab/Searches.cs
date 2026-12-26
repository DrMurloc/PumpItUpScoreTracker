using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Searches : ComponentBase, IDisposable
{
    private const int LongestWait = 900;
    private const int SoonerForEveryLetter = 100;

    private static readonly Found<Chart>[] Charts = new[]
    {
        SampleCharts.Odin, SampleCharts.Altale, SampleCharts.AltaleSingle, SampleCharts.Paradoxx, SampleCharts.ParadoxxLower, SampleCharts.Cleaner, SampleCharts.See, SampleCharts.StarCommand, SampleCharts.SolveMyHurt,
        SampleCharts.SolveMyHurtSingle, SampleCharts.Stager, SampleCharts.Dancing, SampleCharts.Digitalis, SampleCharts.IoliteSky, SampleCharts.Infinity, SampleCharts.PrimaMateria, SampleCharts.EightSix
    }.Select(chart => new Found<Chart>(chart, FoundKind.Chart, chart.Song.Name) { Mix = MixEnum.Phoenix2 }).ToArray();

    private static readonly string[] Artists = ["USAO", "Doin", "Dreamcatcher", "DASU", "BanYa"];

    private readonly List<string> _rivals = ["TWISTR"];

    private Timer? _timer;
    private int _ticks;
    private int _told;
    private int _tries;
    private Chart? _chart;
    private IReadOnlySet<string> _artists = new HashSet<string> { "USAO", "Doin" };

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:9rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page-chart", Draw.Words($"[{_chart?.Song.Name}], told {_told}")),
            Draw.Box("p id=page-rivals", Draw.Words($"[{string.Join(", ", _rivals)}]")), Draw.Box("p id=page-artists", Draw.Words($"[{string.Join(", ", _artists)}]")))));
        builder.AddContent(1, Draw.Part<SearchPicker<Chart>>(("Label", "Chart"), ("id", "chart"), ("Placeholder", "Song or chart"), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<Chart>>>>)FindChartAsync), ("Value", _chart),
            ("Recent", Charts[..3]), ("ValueChanged", EventCallback.Factory.Create<Chart?>(this, chart =>
            {
                _told++;
                _chart = chart;
            }))));
        builder.AddContent(2, Draw.Part<SearchPicker<string>>(("Label", "Add a rival"), ("id", "rival"), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>>)FindPlayer), ("OnPick", EventCallback.Factory.Create<string>(this, _rivals.Add))));
        builder.AddContent(3, Draw.Part<SearchPicker<string>>(("Label", "Artist"), ("id", "artist"), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>>)((words, _) => Task.FromResult(Closest.Among(Artists.Select(name => new Found<string>(name, FoundKind.Plain, name)), words)))),
            ("Values", _artists), ("ValuesChanged", EventCallback.Factory.Create<IReadOnlySet<string>>(this, artists => _artists = artists))));
        builder.AddContent(4, Draw.Part<SearchPicker<string>>(("Label", "Broken"), ("id", "broken"), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>>)((words, _) =>
            ++_tries % 2 == 1 ? throw new TimeoutException() : Task.FromResult<IReadOnlyList<Found<string>>>([new Found<string>(words, FoundKind.Plain, $"{words}, found")])))));
        builder.AddMarkupContent(5, """<p><input id="own" aria-label="A box of the page" /></p><p style="height:60rem"></p>""");
    }

    private static async Task<IReadOnlyList<Found<Chart>>> FindChartAsync(string words, CancellationToken cancel)
    {
        await Task.Delay(Math.Max(0, LongestWait - words.Length * SoonerForEveryLetter), CancellationToken.None);
        return Closest.Among(Charts, words);
    }

    private Task<IReadOnlyList<Found<string>>> FindPlayer(string words, CancellationToken cancel) => Task.FromResult(Closest.Among(
        new[] { "TWISTR", "BRACKETS", "Rocío", "ZEROMISS" }.Select(name => new Found<string>(name, FoundKind.Player, name) { Why = _rivals.Contains(name) ? "Your rival" : null }), words));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
