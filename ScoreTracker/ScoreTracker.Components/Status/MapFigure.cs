namespace ScoreTracker.Components;

[Says("A number on the ground.")]
public sealed record MapFigure(
    [property: Says("The number, already written: “691 ms”. Or “Can’t tell”.")] string Figure,
    [property: Says("What it counts: “slowest 1 in 20 pages”.")] string Words)
{
    [Says("Its sign and its color, when it’s what is wrong.")]
    public Condition Condition { get; init; }
}
