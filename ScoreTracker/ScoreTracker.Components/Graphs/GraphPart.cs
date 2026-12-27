namespace ScoreTracker.Components;

[Says("One piece of a bar.")]
public sealed record GraphPart(
    [property: Says("How much. Below zero it goes the other way.")] double Amount,
    [property: Says("A color’s key. Without one it’s what’s still open.")] string? Color = null)
{
    internal const string Doubles = "chart-doubles";

    internal bool IsDouble => Color == Doubles;
}
