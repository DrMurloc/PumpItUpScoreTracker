namespace ScoreTracker.Components;

[Says("One field a filter can ask about.")]
public sealed record FilterFact([property: Says("As it’s written in a filter.")] string Name, [property: Says("An example value.")] string Sample, [property: Says("What it holds, in a line.")] string Holds)
{
    [Says("The value or the other word a search found it by.")]
    public string? Why { get; init; }

    [Says("How many charts have none. Without a number it isn’t said.")]
    public int? Lacking { get; init; }

    [Says("For the one that’s open.")]
    public FilterInside? Inside { get; init; }
}
