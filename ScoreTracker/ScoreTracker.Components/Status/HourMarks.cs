namespace ScoreTracker.Components;

[Says("A row of things that happened at a moment.")]
public sealed record HourMarks(
    [property: Says("What they are: “Restarts”.")] string Name,
    [property: Says("The mark.")] IconName Icon,
    [property: Says("The moments, the oldest first.")] IReadOnlyList<HourMark> Items)
{
    [Says("Colors the marks: `Danger` for what crashed.")]
    public Tone Tone { get; init; }
}
