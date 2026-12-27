namespace ScoreTracker.Components;

[Says("The towers of one type.")]
public sealed record SkylineStreet(
    [property: Says("“Singles”, “Doubles”, on Rise “Half-Doubles”. Read aloud, not drawn.")] string Name,
    [property: Says("From left to right, the lowest level first.")] IReadOnlyList<FolderTower> Towers);
