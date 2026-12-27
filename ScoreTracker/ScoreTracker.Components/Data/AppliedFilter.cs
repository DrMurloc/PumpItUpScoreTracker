using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("A filter that’s on. One filter is one of these, however much is picked in it.")]
public sealed record AppliedFilter([property: Says("What it’s about: “Level”. Or all of it, where that says enough: “Not passed”.")] string Words)
{
    [Says("What it’s set to: “S20 to S23”. The first two of a long list: “SUNNY, EXC and 3 more”.")]
    public string? Value { get; init; }

    [Says("Takes it off: `EventCallback.Factory.Create(this, …)`, so the page is drawn again.")]
    public EventCallback Off { get; init; }

    [Says("The address without it, so taking it off is a link, and works on a page without a live connection. In place of `Off`.")]
    public string? Href { get; init; }

    [Says("The field it’s set in, by its `data-field` in the panel. Pressing its words opens the panel there.")]
    public string? Field { get; init; }

    [Says("How many there would be without it. For an `EmptyState`, which names the one that brings back the most.")]
    public int Without { get; init; }

    internal string Name => Value == null ? Words : $"{Words}: {Value}";
}
