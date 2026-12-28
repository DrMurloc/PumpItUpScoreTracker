namespace ScoreTracker.Components;

[Says("Where something stands in the text, counted in letters.")]
public sealed record FilterPlace([property: Says("The first letter.")] int From, [property: Says("Behind the last one. The same as `From` for a bare place between two letters.")] int To);
