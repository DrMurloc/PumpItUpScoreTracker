using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One row. `Kind` picks the look, so no page draws its own.")]
public sealed record Found<T>(
    [property: Says("What you get when it’s picked.")] T Item,
    [property: Says("`Chart`, `Song`, `Player`, `Title` or `Plain`.")] FoundKind Kind,
    [property: Says("What the box shows, and what is matched.")] string Name)
{
    [Says("Matched too, and shown beside the name: a player’s game tag.")]
    public string? Also { get; init; }

    [Says("A quiet line under the name: “#3 in the world”, “19,000 Singles”. A chart has its artist there by itself.")]
    public string? Note { get; init; }

    [Says("Your rival, or in one of your communities: the sign after the name.")]
    public PlayerMark Mark { get; init; }

    [Says("Required for a chart: the bubble depends on it.")]
    public MixEnum? Mix { get; init; }

    [Says("The heading it’s under.")]
    public string? Group { get; init; }

    [Says("What stands at the end of its row: “142 charts”.")]
    public string? End { get; init; }

    [Says("Greys it, and says why it can’t be picked.")]
    public string? Why { get; init; }
}

public enum FoundKind
{
    Chart,
    Song,
    Player,
    Title,
    Plain
}
