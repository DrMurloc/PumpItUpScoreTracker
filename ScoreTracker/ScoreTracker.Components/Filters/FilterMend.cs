namespace ScoreTracker.Components;

[Says("A press that writes another filter.")]
public sealed record FilterMend([property: Says("What stands on its button, and what the field says once it’s pressed.")] IReadOnlyList<FilterPiece> Words, [property: Says("The filter after the press.")] string Text,
    [property: Says("How many charts that is.")] int? Count = null);
