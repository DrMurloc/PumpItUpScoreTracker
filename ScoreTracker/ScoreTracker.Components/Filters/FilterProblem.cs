namespace ScoreTracker.Components;

[Says("What’s wrong with a filter, one thing at a time. While somebody writes it waits until they pause.")]
public sealed record FilterProblem([property: Says("Every wrong place, the one it speaks of first. They’re underlined.")] IReadOnlyList<FilterPlace> At, [property: Says("One short line.")] IReadOnlyList<FilterPiece> Says,
    [property: Says("What mends it, at most three.")] IReadOnlyList<FilterMend> Mends);
