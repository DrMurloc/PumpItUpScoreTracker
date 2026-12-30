using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StepCharts : ComponentBase
{
    public const double Long = 60;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, "<style>[data-stepchart]{position:relative}.stepchart-viewer{display:flex}.stepchart-scroll{height:380px;width:24rem;overflow:auto}.stepchart-minimap{width:64px;height:380px}.sc-panel{position:absolute;height:6rem}.stepchart-tip{position:fixed}</style>");
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Open thread"))));
        var line = Draw.Part<SongLine>(("Bars", SampleSongLines.NineteenFifty), ("Length", Long), ("Hardest", new HardestPart(45, 50)), ("Video", "film"), ("StartsAt", 12.4));
        var dialog = Draw.Part<Dialog>(("Id", "chart"), ("Title", "Odin D23"), ("ChildContent", Draw.All(line, Draw.Box("div class=cd-steps", StepsOf("inner", null, "1")))));
        builder.AddContent(2, Draw.Box("section id=page", StepsOf("outer", dialog)));
        builder.AddMarkupContent(3, "<script type=\"module\" src=\"js/chart-details.js\"></script>");
    }

    private static RenderFragment StepsOf(string id, RenderFragment? inside, string? compact = null) => Draw.Box($"div id={id} data-stepchart data-chart-id={id} data-mix=Phoenix2 data-level=20 data-visibility=StepsOnly{(compact == null ? "" : $" data-compact={compact}")}", Draw.All(
        Draw.Html("""<button type="button" data-stepchart-mode="arrow">Arrows</button><button type="button" data-stepchart-mode="foot">Feet</button><div data-stepchart-chips></div><div class="sc-panel"></div>"""), inside ?? Draw.Html(""),
        Draw.Html("""<div class="stepchart-viewer"><div class="stepchart-scroll" data-stepchart-scroll tabindex="0"></div><div class="stepchart-minicol"><canvas class="stepchart-minimap" data-stepchart-minimap></canvas></div></div><div data-stepchart-legend></div>""")));
}
