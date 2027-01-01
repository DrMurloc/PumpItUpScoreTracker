namespace ScoreTracker.Components;

[Says("What everything stands on, across the foot of the map. It’s one link, like a part.")]
public sealed record MapGround(
    [property: Says("What a `MapTie` calls it.")] string Id,
    [property: Says("Its name.")] string Name,
    [property: Says("In front of the name.")] IconName Icon,
    [property: Says("Where a press leads.")] string Href)
{
    [Says("What’s in it, in a few words.")]
    public string? Holds { get; init; }

    [Says("Colors it: `Broken`, or `NeedsALook`. Give the figure that says so the same one.")]
    public Condition Condition { get; init; }

    [Says("Two or three numbers that say how it’s doing.")]
    public IReadOnlyList<MapFigure> Figures { get; init; } = [];

    [Says("The last hours of one of them, a bar each. Only to look at.")]
    public IReadOnlyList<AmountBar> Bars { get; init; } = [];

    [Says("What a full bar stands for. Without it, the highest of them.")]
    public double? Top { get; init; }
}
