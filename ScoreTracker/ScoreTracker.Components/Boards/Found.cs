namespace ScoreTracker.Components;

[Says("One match of a search. `Kind` picks the look, so no page draws its own.")]
public sealed record Found<T>(
    [property: Says("What you get when it’s picked.")] T Item,
    [property: Says("`Chart`, `Song`, `Player`, `Title` or `Plain`.")] FoundKind Kind,
    [property: Says("What the box shows, and what is matched.")] string Name);

public enum FoundKind
{
    Chart,
    Song,
    Player,
    Title,
    Plain
}
