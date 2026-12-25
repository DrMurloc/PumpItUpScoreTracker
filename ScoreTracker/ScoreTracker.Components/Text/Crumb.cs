namespace ScoreTracker.Components;

[Says("A step: what it’s called and where it goes.")]
public sealed record Crumb([property: Says("What it’s called.")] string Text, [property: Says("Where it goes.")] string Href);
