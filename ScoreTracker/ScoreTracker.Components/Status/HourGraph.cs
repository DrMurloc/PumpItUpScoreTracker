namespace ScoreTracker.Components;

[Says("One graph: a bar an hour.")]
public sealed record HourGraph(
    [property: Says("What it counts: “Database timeouts”.")] string Name,
    [property: Says("One for each of the hours. Nothing for an hour nobody knows about: it’s hatched, where an hour with none is empty.")] IReadOnlyList<AmountBar?> Bars)
{
    [Says("What a full bar stands for; a higher one is as high. Without it, the highest of them.")]
    public double? Top { get; init; }
}
