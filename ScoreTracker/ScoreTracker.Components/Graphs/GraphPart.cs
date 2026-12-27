namespace ScoreTracker.Components;

[Says("One piece of a bar.")]
public sealed record GraphPart(
    [property: Says("How much. Below zero it goes the other way.")] double Amount,
    [property: Says("A color’s key. It’s how the piece finds its words: one of the card’s `Keys` has the same color. Without one it’s what’s still open.")] string? Color = null)
{
    internal const string Doubles = "chart-doubles";

    private const string StillOpen = "fill-3";

    internal string Ink => Color ?? StillOpen;

    internal bool IsDouble => Color == Doubles;
}
