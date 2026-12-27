using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One tower of `Skyline`: a folder, or several that share it.")]
public sealed record FolderTower(
    [property: Says("“Double 23”, “Singles up to 12”, “Co-op”. Read aloud with its numbers, and no two are called the same.")] string Name,
    [property: Says("Its color.")] ChartType Type,
    [property: Says("One for each chart passed. Empty for a folder nobody has passed anything in yet.")] IReadOnlyList<TowerLight> Lights)
{
    [Says("The level in its bubble. Without it, it’s a tower of several folders.")]
    public int? Level { get; init; }

    [Says("What stands under it in the place of a bubble, very short: “to 12”, “Co-op”. Without either it’s the type’s own letter.")]
    public string? Sign { get; init; }
}
