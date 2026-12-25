namespace ScoreTracker.Components;

[Says("One level on the way.")]
public sealed record BarMark([property: Says("Its word, above the bar: “LV.2”.")] string Words, [property: Says("Where it is, in the bar’s own numbers.")] double At);
