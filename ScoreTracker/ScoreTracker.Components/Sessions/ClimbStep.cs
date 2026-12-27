namespace ScoreTracker.Components;

[Says("What one session did to it, in the climb’s own numbers.")]
public sealed record ClimbStep([property: Says("Where it stood before the session.")] double Before, [property: Says("Where the session left it.")] double After);
