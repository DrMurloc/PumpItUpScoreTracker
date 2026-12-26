using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Fields;

public sealed class DrawnSaveBar : SaveBar
{
    [Parameter]
    [EditorRequired]
    public string Is { get; set; } = "";

    protected override string State => Is;
}
