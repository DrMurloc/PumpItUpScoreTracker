using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("A few letters in one color. A line that holds a piece of a filter is a list of them.")]
public sealed record FilterPiece([property: Says("Its letters, as text: nothing in them is markup.")] string Text,
    [property: Says("What they are, and so their color. `Words` is plain language, anything else is part of a filter and set as code.")] FilterInk Ink = FilterInk.Words)
{
    [Says("The side of a level, for its color. None for either side.")]
    public ChartTypeCategory? Side { get; init; }

    [Says("The letters of a row that somebody has typed.")]
    public bool IsTyped { get; init; }
}
