using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Web.Components.ChartDetails;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DetailsOnItsSide : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Part<ChartDetailsStyles>());
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Odin D23"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Odin D23"), ("Flush", true), ("data-cd", ""),
            ("ChildContent", Draw.Box("div class=cd-lead", Draw.All(
                Draw.Box("div class=cd-film", Draw.All(
                    Draw.Part<ChartVideo>(("id", "film"), ("Song", SampleCharts.Odin.Song), ("Source", "https://www.youtube.com/embed/odin"), ("Fills", true)),
                    Draw.Box("div class=cd-song", Draw.Part<SongLine>(("Bars", SampleSongLines.NineteenFifty), ("Length", SampleSongLines.NineteenFiftyLasts), ("Hardest", SampleSongLines.AnchorRun), ("Video", "film"))))),
                Draw.Html("""<section class="cd-yours" style="height:180px">988,643</section>""")))),
            ("Beside", Draw.Box("div class=cd-about", Draw.Part<Tabs>(("Label", "Odin"), ("Items", new[] { new TabItem("Scores", "Scores"), new TabItem("Stats", "Stats") }), ("Value", "Scores"),
                ("ChildContent", (RenderFragment<string>)(_ => Draw.Html("""<div style="height:1500px">The board</div>""")))))),
            ("Foot", Draw.All(Draw.Part<Button>(("Kind", Kind.Quiet), ("ChildContent", Draw.Words("Cancel"))), Draw.Part<Button>(("Kind", Kind.Primary), ("data-saves", ""), ("ChildContent", Draw.Words("Save score")))))));
        builder.AddMarkupContent(3, "<script type=\"module\" src=\"js/chart-details.js\"></script>");
    }
}
