using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ChartBeside : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, "<style>.tall{height:1500px}</style>");
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Odin D23"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Odin D23"),
            ("ChildContent", Draw.Html("""<div class="tall">The video</div>""")),
            ("Beside", Draw.Html("""<div class="cd-about"><div class="tall">The numbers</div><div class="like"><div data-chart="kugutsu"><button type="button" class="name" id="kugutsu">Kugutsu</button></div></div></div>"""))));
    }
}
