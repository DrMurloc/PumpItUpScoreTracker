namespace ScoreTracker.Components;

[Says("One step.")]
public sealed record TickStep(
    [property: Says("What it does: “Read the delivery note”.")] string Title,
    [property: Says("It waits, it’s running, it’s done, or it failed.")] TickState State = TickState.Waiting)
{
    [Says("What it found, once it’s done: “12 boxes, 340 tokens”. Or why it failed.")]
    public string? Note { get; init; }
}
