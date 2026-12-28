namespace ScoreTracker.Components;

[Says("Fields under one heading.")]
public sealed record FactGroup([property: Says("The heading, and the button that leads to it.")] string? Title, [property: Says("Its fields.")] IReadOnlyList<FilterFact> Facts);
