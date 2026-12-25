using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ScoreTracker.Components;

internal sealed class OpenerButton : ComponentBase
{
    [CascadingParameter]
    private BoxBeside? Box { get; set; }

    [Parameter]
    public string Class { get; set; } = "";

    [Parameter]
    public IReadOnlyDictionary<string, object>? More { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "type", "button");
        builder.AddMultipleAttributes(2, (Box?.OpenedBy(More) ?? More)!);
        builder.AddAttribute(3, "class", Class);
        builder.AddContent(4, ChildContent);
        builder.CloseElement();
    }
}
