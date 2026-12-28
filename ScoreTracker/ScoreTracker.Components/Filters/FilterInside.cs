namespace ScoreTracker.Components;

[Says("What a field shows once it’s open.")]
public sealed record FilterInside([property: Says("How many charts have one.")] int Has, [property: Says("Of how many. Where all have one, nothing is said.")] int Of,
    [property: Says("Tips, an example, other words for it: a short line each.")] IReadOnlyList<IReadOnlyList<FilterPiece>> Lines, [property: Says("The signs to begin with. A press adds a condition.")] FilterOffers Signs,
    [property: Says("The values to pick at once.")] FilterOffers? Values = null);
