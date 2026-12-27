namespace ScoreTracker.Components;

[Says("One mark under a graph and what it means.")]
public sealed record GraphKey(
    [property: Says("What’s drawn, the same as in the graph: `Line`, `Dashed`, `Step`, `Area`, `Band`, `Bar`, `Split` for a double, `Open` for “likely more”, `Faint` or `You`.")] Mark Mark,
    [property: Says("Its words, and the head over its numbers.")] string Words,
    [property: Says("A color’s key, for bars that have one each. A line and a part bring their own.")] string? Color = null)
{
    [Says("Whether its line is there. Set it, and a press takes the line away or brings it back.")]
    public bool? On { get; init; }
}
