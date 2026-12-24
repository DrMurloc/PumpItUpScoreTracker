using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Nest : ComponentBase
{
    private bool _open;

    [Parameter]
    public string Name { get; set; } = "";

    [Parameter]
    public bool InAMenu { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var load = EventCallback.Factory.Create(this, () => _open = true);
        builder.AddContent(0, Opener("press", ("Opens", $"{Name}-press")));
        builder.AddContent(1, Opener("code", ("OnClick", load)));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", $"{Name}-press"), ("Title", "By a press"), ("Size", Size.Small), ("ChildContent", Draw.Html("""<input aria-label="Why" />"""))));
        builder.AddContent(3, Draw.Part<Dialog>(("Id", $"{Name}-code"), ("Title", "From code"), ("Size", Size.Small), ("Open", _open),
            ("OpenChanged", EventCallback.Factory.Create<bool>(this, open => _open = open)), ("ChildContent", Draw.Words("Loaded."))));
    }

    private RenderFragment Opener(string how, (string, object?) opens)
    {
        (string, object?)[] all = [("id", $"{Name}-by-{how}"), ("ChildContent", Draw.Words($"By {how}")), opens];
        return InAMenu ? Draw.Part<MenuItem>(all) : Draw.Part<Button>(all);
    }
}
