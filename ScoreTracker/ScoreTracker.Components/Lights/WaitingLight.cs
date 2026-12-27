namespace ScoreTracker.Components;

[Says("A light that isn’t on the map yet, and the button that brings it there.")]
public sealed record WaitingLight(
    [property: Says("What the press does: “Set your country”.")] string Words,
    [property: Says("The `Id` of the dialog it opens.")] string Opens)
{
    [Says("The `Key` of the place it waits in too, once the reader is inside. Everywhere else it waits on the whole map only.")]
    public string? AlsoInside { get; init; }
}
