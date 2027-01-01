namespace ScoreTracker.Components;

[Says("The one thing behind it all.")]
public sealed record MapCause(
    [property: Says("The `Id` of the part, the server or the ground.")] string Id,
    [property: Says("The sentence over what it takes with it, on a phone: “The database takes this with it”.")] string Words)
{
    [Says("Nothing has stopped: somebody asks what would happen if it did. The parts it wouldn’t touch step back.")]
    public bool WhatIf { get; init; }
}
