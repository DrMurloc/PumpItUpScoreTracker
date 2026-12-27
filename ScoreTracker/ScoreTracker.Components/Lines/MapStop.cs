using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One of the three stops.")]
public sealed record MapStop([property: Says("Its name.")] string Name)
{
    [Says("A number over the name, already written: “1,116”.")]
    public string? Figure { get; init; }

    [Says("A `Monogram` or an `Icon` over the name, where there’s no number.")]
    public RenderFragment? Picture { get; init; }

    [Says("One muted line under the name.")]
    public string? Note { get; init; }

    [Says("Makes it a link.")]
    public string? Href { get; init; }

    [Says("What the link opens, with an arrow: “Ways in”.")]
    public string? Opens { get; init; }

    [Says("It’s open: what it shows stands with the map.")]
    public bool Current { get; init; }

    [Says("A button in the stop on a phone, when the lines wait for it. Not on a link. Elsewhere there’s no room for it, and the page has it beside the map.")]
    public RenderFragment? OnAPhone { get; init; }
}
