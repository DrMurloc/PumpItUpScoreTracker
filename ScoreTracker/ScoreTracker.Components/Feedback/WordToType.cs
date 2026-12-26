using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed class WordToType : TextField
{
    [Parameter]
    public string Word { get; set; } = "";

    [Parameter]
    public string Sentence { get; set; } = "";

    internal override RenderFragment Name => builder =>
    {
        var parts = Sentence.Split("{0}");
        builder.AddContent(0, parts[0]);
        builder.OpenElement(1, "b");
        builder.AddAttribute(2, "translate", "no");
        builder.AddContent(3, Word);
        builder.CloseElement();
        builder.AddContent(4, parts[^1]);
    };
}
