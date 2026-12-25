using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Data;

public sealed class ShownCodeBlock : CodeBlock
{
    protected override void OnInitialized() => Shown = true;
}
