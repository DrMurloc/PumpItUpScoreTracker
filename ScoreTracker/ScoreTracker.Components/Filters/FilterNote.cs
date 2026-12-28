namespace ScoreTracker.Components;

[Says("What works, and may not mean what somebody thinks.")]
public sealed record FilterNote([property: Says("One short line.")] IReadOnlyList<FilterPiece> Says, [property: Says("What would say it otherwise.")] IReadOnlyList<FilterMend> Mends);
