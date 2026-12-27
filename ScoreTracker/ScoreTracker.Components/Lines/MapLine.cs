using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One line of a map. It’s always a link.")]
public sealed record MapLine(
    [property: Says("It keeps its line as long as it has the same one.")] string Id,
    [property: Says("What it is: “Invite links”.")] string Name,
    [property: Says("What it means, and so its shape, as on a `Line`.")] LineKind Kind,
    [property: Says("Where a press leads: what this line shows.")] string Href)
{
    [Says("How it stands, in a word or two at its end: “2 open”, or a `Time`.")]
    public RenderFragment? State { get; init; }

    [Says("Colors the state and the line: `Caution` for what needs a look soon, `Danger` for what broke. A `Broken` one without a tone is grey.")]
    public Tone Tone { get; init; }

    [Says("One sentence about it. It has room for two lines.")]
    public RenderFragment? Note { get; init; }

    [Says("What ran on it, a bar a day. The state or the note says what they add up to.")]
    public IReadOnlyList<SmallBar> Bars { get; init; } = [];

    [Says("In front of the name.")]
    public IconName? Icon { get; init; }

    [Says("What the icon says aloud: “Key”.")]
    public string? IconLabel { get; init; }

    [Says("A few letters behind the name, in the code font: “…9f3e”.")]
    public string? Code { get; init; }

    [Says("It runs from the later stop to the earlier one, and so does its arrow.")]
    public bool Back { get; init; }

    [Says("It’s open: it lights up, and what it shows stands right after it on a phone.")]
    public bool Current { get; init; }
}
