using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("Where somebody stands in one of the groups that are in the page.")]
public sealed record PlaceIn(
    [property: Says("The group’s `Id`.")] string Group,
    [property: Says("Among its players alone.")] int Place)
{
    [Says("Without the group’s own sign, which everybody in it would have.")]
    public PlayerMark Mark { get; init; }

    [Says("One line under your own name, as `UnderYou` on Board.")]
    public RenderFragment? Under { get; init; }
}
