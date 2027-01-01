namespace ScoreTracker.Components;

[Says("One thing hangs on another.")]
public sealed record MapTie(
    [property: Says("The `Id` of what it hangs on: a part, a server or the ground.")] string From,
    [property: Says("The `Id` of the part that hangs on it.")] string To)
{
    [Says("Lights the line: `Broken`, `NeedsALook`, `AtItsHour`, or `GoesOn`, which is dashed. Say the same in the news of the part it leads to.")]
    public Condition Condition { get; init; }
}
