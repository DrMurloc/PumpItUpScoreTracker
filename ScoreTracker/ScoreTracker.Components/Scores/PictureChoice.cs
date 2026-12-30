using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One picture of a set of your own.")]
public sealed record PictureChoice([property: Says("What’s picked.")] string Id, [property: Says("Its name, under the picture.")] string Name)
{
    [Says("The address of its picture.")]
    public string? Picture { get; init; }

    [Says("Something drawn, in place of a picture.")]
    public RenderFragment? Drawn { get; init; }

    [Says("The address of a second version of the picture. A 2 stands on the first one, and the page offers both.")]
    public string? Second { get; init; }

    [Says("What it takes, after its name: “with a miss or more”.")]
    public string? Note { get; init; }

    [Says("A word on the picture: “Now”.")]
    public string? Mark { get; init; }

    [Says("The name it stands under, with the others of it. Those without one stand under a line.")]
    public string? Group { get; init; }
}
