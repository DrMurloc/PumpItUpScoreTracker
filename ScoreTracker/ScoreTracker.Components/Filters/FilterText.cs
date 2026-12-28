namespace ScoreTracker.Components;

[Says("A text, and where its caret goes.")]
public sealed record FilterText([property: Says("All of it.")] string Text, [property: Says("The place of the caret in it.")] int Caret);
