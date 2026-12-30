using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class PlainLists : SitePart
{
    public const int Songs = 40;

    [Parameter] public bool GivesWayAtItsEnd { get; set; }

    [Parameter] public ListLook Look { get; set; } = ListLook.OfCharts;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, """<link rel="stylesheet" href="css/site.css" /><div data-panel="bar" style="position:sticky;top:0;height:3rem;z-index:1"></div><style>.plain li { height: 4rem } .read li { height: 6rem }</style>""");
        builder.AddContent(1, HidesAsTheSiteDoes);
        builder.AddContent(2, Draw.Box($"div class={Look.Page}", All(
            Element("div", All(Draw.Words($"{Songs} charts"), List("plain")), null, ("class", Look.Plain), ("data-plain-list", ""), ("data-gives-way-at-end", GivesWayAtItsEnd)),
            Draw.Html("""<script src="js/plain-list.js"></script>"""),
            Draw.Live<LiveList>(("Look", Look.Live), ("ShowsThatItWaits", Look.ShowsThatItWaits)))));
    }

    internal static RenderFragment List(string look) => Draw.Html($"<ul class=\"{look}\">{string.Concat(Enumerable.Range(1, Songs).Select(song => $"<li><a href=\"/Lab/Rows?song={song}\">Song {song}</a></li>"))}</ul>");
}

public sealed class LiveList : SitePart
{
    private bool _isRead;

    [Parameter] public string Look { get; set; } = "";

    [Parameter] public bool ShowsThatItWaits { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await AnswerAsync();
        _isRead = true;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Drawn);
        if (!_isRead && !ShowsThatItWaits) return;
        builder.AddContent(1, Element("div", _isRead ? All(Draw.Html("""<p style="height:15rem">What narrows it down</p>"""), PlainLists.List("read"), Draw.Html("""<nav id="pager">Page 2</nav>""")) : Draw.Html("""<p id="waiting">One moment</p>"""), null,
            ("class", $"live {Look}"), ("data-island-ready", _isRead)));
    }
}

public sealed record ListLook(string Page, string Plain, string Live, bool ShowsThatItWaits = true)
{
    public static readonly ListLook OfCharts = new("srp", "srp-plain", "srp-live");
    public static readonly ListLook OfTiers = new("tier-lists", "tier-plain", "tier-page");
    public static readonly ListLook OfMixChanges = new("mc", "mc-lists", "mc-live", false);
}
