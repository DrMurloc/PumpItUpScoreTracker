using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Fields;

public sealed class LookingTextField : TextField
{
    protected override void OnInitialized() => LooksItUp = true;
}
