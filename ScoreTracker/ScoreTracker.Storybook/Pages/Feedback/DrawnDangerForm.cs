using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Feedback;

public sealed class DrawnDangerForm : DangerForm
{
    [Parameter]
    public string? Word { get; set; }

    protected override void OnInitialized() => (IsTicked, Typed) = (Word == null, Word ?? "");
}
