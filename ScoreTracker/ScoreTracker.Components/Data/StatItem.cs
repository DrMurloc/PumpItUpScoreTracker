using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One number.")]
public sealed record StatItem([property: Says("Its name, above it.")] string Label, [property: Says("Already written for the reader. Null is a dash: say why in `Note`.")] string? Value)
{
    [Says("A second value beside the first, with its name: a rival, or what it was.")]
    public StatOther? Other { get; init; }

    [Says("A picture as the value: a grade, a bubble.")]
    public RenderFragment? Picture { get; init; }

    [Says("Small, after the number.")]
    public string? Unit { get; init; }

    [Says("One muted line under it.")]
    public string? Note { get; init; }

    [Says("A “?” after the label that opens a `HelpTip`.")]
    public HelpText? Help { get; init; }

    [Says("Its place on a board and how many are on it: `new(6, 11)` is “#6 of 11” over a dot for each player, yours the tallest and in the mix’s color. Past 24 players there are only the words. A first is gold and has its own, such as “Most on the board”. `new(null, 11)` is “Not on the board”. `Against` marks one more player, between the two in height.")]
    public Standing? Standing { get; init; }

    [Says("A Change beside it. Beside a place, “#" + "754”, it counts places.")]
    public double? Change { get; init; }

    [Says("Makes it a link, with an arrow.")]
    public string? Href { get; init; }

    [Says("Makes it a button that filters what’s under it.")]
    public Action? OnPress { get; init; }

    [Says("The one you’re on, or the filter that’s on. No arrows in such a set.")]
    public bool Current { get; init; }

    [Says("Colors the number when its name says the same: `Good` for what you’re ahead on, `Danger` for what failed.")]
    public Tone Tone { get; init; }

    [Says("A color’s key, drawn as a square before the name: `chart-singles`. The key of a graph.")]
    public string? Key { get; init; }

    [Says("A line of its own at the bottom, for the bar of a number that has an end. Not in rows.")]
    public RenderFragment? Under { get; init; }
}

public sealed record StatOther(string Name, string? Value)
{
    public RenderFragment? Picture { get; init; }
}

public sealed record Standing(int? Place, int Of)
{
    public string? Words { get; init; }

    public (string Name, int Place)? Against { get; init; }
}
