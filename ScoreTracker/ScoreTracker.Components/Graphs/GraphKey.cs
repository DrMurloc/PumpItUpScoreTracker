namespace ScoreTracker.Components;

[Says("One mark under a graph and what it means.")]
public sealed record GraphKey(
    [property: Says("What’s drawn, the same as in the graph: `Line`, `Dashed`, `Step`, `Area`, `Band`, `Bar`, `Split` for a double, `Open` for “likely more”, `Faint` or `You`.")] Mark Mark,
    [property: Says("Its words, and the head over its numbers. A line’s key has the line’s own name: that’s how the two find each other, and one without its line isn’t shown.")] string Words,
    [property: Says("A color’s key, the one its bars or its pieces of a bar are drawn in: that’s how those find their words, and what finds none is called “Other”. Without a color it’s `mix-primary`, like a bar’s. A line brings its own.")] string? Color = null)
{
    [Says("Whether its line is there. Set it, and a press takes the line away or brings it back. The first twelve lines can go.")]
    public bool? On { get; init; }
}
