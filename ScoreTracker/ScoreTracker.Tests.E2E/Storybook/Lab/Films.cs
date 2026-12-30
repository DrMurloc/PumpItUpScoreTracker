using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Films : ComponentBase, IDisposable
{
    private static readonly (Song Song, string Source)[] Charts =
    [
        (SampleCharts.Odin.Song, "https://www.youtube.com/embed/odin"), (SampleCharts.Altale.Song, "https://www.youtube.com/embed/altale")
    ];

    private static readonly IReadOnlyList<SongBar>[] Bars = [SampleSongLines.NineteenFifty, SampleSongLines.Paradoxx];

    private Timer? _timer;
    private int _ticks;
    private int _at;
    private string _goal = "SSS";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var (song, source) = Charts[_at];
        builder.AddContent(0, Draw.Box("div style=height:2rem;overflow:hidden", Draw.Box("b id=ticks", Draw.Words(_ticks))));
        builder.AddMarkupContent(1, """<p><input id="word" aria-label="A word" /></p>""");
        builder.AddContent(2, Draw.Part<ChartVideo>(("id", "film"), ("Song", song), ("Source", source), ("From", 73.4)));
        builder.AddContent(3, Draw.Box("div style=width:min(400px,100%);padding-top:1rem", Draw.Part<SongLine>(("Bars", Bars[_at]), ("Length", 120.0), ("Hardest", new HardestPart(60, 80)), ("Video", "film"), ("StartsAt", 12.4))));
        builder.AddContent(4, Draw.Part<NextChart>(("Song", Charts[(_at + 1) % Charts.Length].Song), ("OnClick", EventCallback.Factory.Create(this, () => _at = (_at + 1) % Charts.Length))));
        builder.AddContent(5, Draw.Part<Button>(("Opens", "box"), ("id", "open-box"), ("ChildContent", Draw.Words("Open the dialog"))));
        builder.AddContent(6, Draw.Part<Dialog>(("Id", "box"), ("Title", "Another one"), ("ChildContent", Draw.Part<ChartVideo>(("id", "inside"), ("Song", SampleCharts.Infinity.Song), ("Source", "https://www.youtube.com/embed/infinity"), ("Fills", true)))));
        builder.AddContent(7, Draw.Part<Button>(("Opens", "wide"), ("id", "open-wide"), ("ChildContent", Draw.Words("Open two columns"))));
        builder.AddContent(8, Draw.Part<Dialog>(("Id", "wide"), ("Title", "Two columns"), ("ChildContent", Lines("Left")), ("Beside", Lines("Right"))));
        builder.AddContent(9, Draw.Box("div id=row", Draw.Part<SongLine>(("Bars", SampleSongLines.NineteenFifty), ("Length", 120.0), ("Hardest", SampleSongLines.AnchorRun), ("Runs", SampleSongLines.SomewhereElse), ("OftenEndAt", (double?)34.7), ("YouEndedAt", (double?)83))));
        builder.AddContent(10, Draw.Part<GradeGoals>(("Goals", SampleGoals.AfterAPass), ("Mix", MixEnum.Phoenix2), ("Best", (int?)SampleGoals.Best), ("Value", _goal), ("ValueChanged", EventCallback.Factory.Create<string>(this, goal => _goal = goal))));
    }

    private static RenderFragment Lines(string side) => Draw.Html(string.Concat(Enumerable.Range(1, 60).Select(line => $"<p>{side} {line}</p>")));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
