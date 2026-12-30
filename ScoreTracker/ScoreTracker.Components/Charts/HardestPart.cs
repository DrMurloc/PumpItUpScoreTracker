namespace ScoreTracker.Components;

[Says("The hardest part of a chart. It has a line under its bars.")]
public sealed record HardestPart([property: Says("The second of the song it starts at.")] double From, [property: Says("The second it ends at.")] double To)
{
    [Says("What it’s made of: “Bracket Runs”. It’s the first to go where there’s no room for all of the row.")]
    public string? Skill { get; init; }
}
