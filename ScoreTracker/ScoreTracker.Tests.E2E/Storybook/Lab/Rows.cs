using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Rows : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var name in new[] { "odin", "altale" })
            builder.AddContent(0, Draw.All(Draw.Part<Button>(("data-asks", name), ("ChildContent", Draw.Words($"Details of {name}"))), Draw.Html($"""<div data-slot="{name}" hidden><i class="wait">On its way</i></div>""")));
        builder.AddContent(1, Draw.Part<Button>(("data-asks", "paradoxx"), ("Opens", "paradoxx"), ("ChildContent", Draw.Words("Open paradoxx"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "paradoxx"), ("Title", "Paradoxx"), ("ChildContent", Draw.Html("""<div data-slot="paradoxx"><i class="wait">On its way</i></div>"""))));
        builder.AddContent(3, Draw.Live<Pieces>());
    }
}

public sealed class Pieces : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder) =>
        builder.AddContent(0, Draw.Part<OnDemand>(("ChildContent", (RenderFragment<string>)(name => Draw.Part<Piece>(("Name", name))))));
}

public sealed class Piece : ComponentBase
{
    private int _pressed;

    [Parameter]
    public string Name { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "class", "piece");
        builder.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => _pressed++));
        builder.AddContent(3, $"{Name}, pressed {_pressed}");
        builder.CloseElement();
    }
}
