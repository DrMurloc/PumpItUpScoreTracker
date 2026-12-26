using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Fields;

public sealed class DrawnFileDrop : FileDrop
{
    public const string Name = "IMG_2043.jpg";

    [Parameter]
    public GivenFile Shows { get; set; } = new(Name, 3_100_000);

    protected override void OnInitialized() => Given = Shows;
}
