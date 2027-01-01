namespace ScoreTracker.Components;

[Says("A row of amounts, a bar a day, over the others.")]
public sealed record WallAmounts(
    [property: Says("What they count: “Restarts”.")] string Name,
    [property: Says("One for each of the thirty days, the oldest first and today last. Nothing for a day nobody knows about.")] IReadOnlyList<AmountBar?> Days)
{
    [Says("What a full bar stands for; a higher one is as high. Without it, the highest of them.")]
    public double? Top { get; init; }

    [Says("The last one in words, at the end of the row: “3 today”.")]
    public string? Now { get; init; }
}
