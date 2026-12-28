namespace ScoreTracker.Components;

[Says("One condition in plain words.")]
public sealed record FilterWord([property: Says("What it’s about: “Level”. Empty where the value says it all.")] string Label, [property: Says("What it asks for: “S20 to S22”.")] string Value);
