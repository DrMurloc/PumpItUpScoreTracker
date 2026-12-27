namespace ScoreTracker.Components;

[Says("A place on an axis with its words: a line through a graph, or what stands along a scale. A plain number does as well.")]
public sealed record GraphMark(
    [property: Says("Where it is, in the axis’ own numbers. Among days or words it’s the step, counted from 0.")] double At,
    [property: Says("Its words. On a line the number comes after them, where the scale doesn’t have it already.")] string Words)
{
    public static implicit operator GraphMark(double at) => new(at, "");
}
