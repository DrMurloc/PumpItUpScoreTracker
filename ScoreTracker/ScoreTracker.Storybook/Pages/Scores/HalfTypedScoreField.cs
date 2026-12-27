using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Scores;

public sealed class HalfTypedScoreField : ScoreField
{
    [Parameter]
    [EditorRequired]
    public string Typed { get; set; } = "";

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        StartWith(Typed);
    }
}
