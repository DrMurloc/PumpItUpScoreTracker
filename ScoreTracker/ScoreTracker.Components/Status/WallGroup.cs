namespace ScoreTracker.Components;

[Says("Rows that belong together, with a line over them.")]
public sealed record WallGroup(
    [property: Says("What they have in common. It’s only read aloud.")] string Name,
    [property: Says("The rows.")] IReadOnlyList<WallRow> Rows);
