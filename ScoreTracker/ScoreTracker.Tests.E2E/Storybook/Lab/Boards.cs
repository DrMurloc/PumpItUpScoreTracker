using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Boards : ComponentBase, IDisposable
{
    private const int PerPage = 50;

    private static readonly IReadOnlyList<SampleEntry> All = SampleRanking.All;

    private static readonly Column<SampleEntry>[] Columns = [new("PUMBILITY", entry => entry.Pumbility.ToString("N2"))];

    private Timer? _timer;
    private int _ticks;
    private int _page = 3;
    private int _more = 4;

    [Inject]
    private NavigationManager Site { get; set; } = null!;

    [SupplyParameterFromQuery]
    public int? Page { get; set; }

    [SupplyParameterFromQuery]
    public string? Foot { get; set; }

    [SupplyParameterFromQuery]
    public int? Slow { get; set; }

    private int At => Math.Clamp(Page ?? 1, 1, (All.Count - 1) / PerPage + 1);

    private string Address => $"{new Uri(Site.Uri).AbsolutePath}?{(Foot == null ? "" : "foot=1&")}page=";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Foot != null) builder.AddMarkupContent(0, "<style>:root{--dock:4rem}</style><div id=\"dock\" style=\"position:fixed;z-index:40;inset:auto 0 0;height:4rem;background:#456\"></div>");
        builder.AddContent(1, Draw.Box("div style=height:2rem;overflow:hidden", Draw.Box("b id=ticks", Draw.Words(_ticks))));
        builder.AddMarkupContent(2, "<p style=\"height:12rem\">Above the board</p>");
        builder.AddContent(3, Draw.Box("div id=world", Draw.Part<Board<SampleEntry>>(("Rows", All.Skip((At - 1) * PerPage).Take(PerPage).ToArray()), ("Columns", Columns), ("Count", All.Count), ("Page", At), ("PageHref", (int page) => $"{Address}{page}"),
            ("You", SampleRanking.Nightjar), ("Gap", "2.35 to #753"), ("Empty", "Nobody"), ("aria-label", "World"), ("Under", (RenderFragment<SampleEntry>)(entry => Draw.Part<FactRows>(("Items", new Fact[] { new("Average score", $"{entry.Average:N0}") })))),
            ("Find", (Func<string, CancellationToken, Task<IReadOnlyList<Found<SampleEntry>>>>)FindAsync))));
        builder.AddMarkupContent(4, "<p style=\"height:50rem\">Under the board</p>");
        builder.AddContent(5, Draw.Box("ol id=turned", Draw.All(Enumerable.Range((_page - 1) * PerPage + 1, PerPage).Select(place => Draw.Box("li", Draw.Words($"Number {place}"))).ToArray())));
        builder.AddContent(6, Draw.Box("div id=turner", Draw.Part<Pager>(("Page", _page), ("Count", 200), ("PageChanged", EventCallback.Factory.Create<int>(this, page => _page = page)))));
        builder.AddContent(7, Draw.Box("ul id=feed", Draw.All(Enumerable.Range(1, Math.Min(_more, 10)).Select(row => Draw.Box("li", Draw.Html($"<a href=\"#\">Night {row}</a>"))).ToArray())));
        builder.AddContent(8, Draw.Box("div id=more", Draw.Part<Pager>(("LoadMore", true), ("Page", (_more + 3) / 4), ("PerPage", 4), ("Count", 10), ("PageChanged", EventCallback.Factory.Create<int>(this, page => _more = page * 4)))));
    }

    private async Task<IReadOnlyList<Found<SampleEntry>>> FindAsync(string words, CancellationToken stop)
    {
        await Task.Delay(Slow ?? 0, stop);
        return All.Where(entry => entry.Player.Name.Contains(words, StringComparison.OrdinalIgnoreCase)).Select(entry => new Found<SampleEntry>(entry, FoundKind.Player, entry.Player.Name)).ToArray();
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
