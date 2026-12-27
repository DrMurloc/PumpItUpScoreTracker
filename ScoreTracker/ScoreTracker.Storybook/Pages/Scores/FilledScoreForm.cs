using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Scores;

public sealed class FilledScoreForm : ScoreForm
{
    [Parameter]
    [EditorRequired]
    public ScoreEntry Typed { get; set; } = null!;

    protected override void OnInitialized() => StartWith(Typed);
}
