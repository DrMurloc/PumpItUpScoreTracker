using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class PlainLists : SitePart
{
    public const int Songs = 40;

    [Parameter] public bool GivesWayAtItsEnd { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, """<link rel="stylesheet" href="css/site.css" /><div data-panel="bar" style="position:sticky;top:0;height:3rem;z-index:1"></div><style>.read li { height: 6rem }</style>""");
        builder.AddContent(1, Draw.Box("div class=srp", All(
            Element("div", All(Draw.Words($"{Songs} charts"), List("srp-plain-charts")), null, ("class", "srp-plain"), ("data-plain-list", ""), ("data-gives-way-at-end", GivesWayAtItsEnd)),
            Draw.Html("""<script src="js/plain-list.js"></script>"""),
            Draw.Live<LiveList>())));
    }

    internal static RenderFragment List(string look) => Draw.Html($"<ul class=\"{look}\">{string.Concat(Enumerable.Range(1, Songs).Select(song => $"<li><a href=\"/Lab/Rows?song={song}\">Song {song}</a></li>"))}</ul>");
}

public sealed class LiveList : SitePart
{
    private bool _isRead;

    protected override async Task OnInitializedAsync()
    {
        await AnswerAsync();
        _isRead = true;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Drawn);
        builder.AddContent(1, Element("div", _isRead ? All(Draw.Html("""<p style="height:15rem">What narrows it down</p>"""), PlainLists.List("read"), Draw.Html("""<nav id="pager">Page 2</nav>""")) : Draw.Html("""<p id="waiting">One moment</p>"""), null,
            ("class", "srp-live"), ("data-island-ready", _isRead)));
    }
}
