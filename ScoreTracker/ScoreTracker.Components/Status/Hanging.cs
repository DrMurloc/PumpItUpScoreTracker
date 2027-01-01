namespace ScoreTracker.Components;

[Says("One thing at either end.")]
public sealed record Hanging(
    [property: Says("Its name.")] string Name,
    [property: Says("In front of the name.")] IconName Icon,
    [property: Says("Where a press leads.")] string Href,
    [property: Says("What it means when one of them stops: “Stops without it”, “Keeps last week’s prices”.")] string Words)
{
    [Says("How it is right now: its sign, at the end, and the color of its line.")]
    public Condition Condition { get; init; }
}
