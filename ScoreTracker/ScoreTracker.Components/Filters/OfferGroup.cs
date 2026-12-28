namespace ScoreTracker.Components;

[Says("Rows under one small heading.")]
public sealed record OfferGroup([property: Says("The heading, “Filter by”. None for the only group, or the last.")] string? Title, [property: Says("Its rows.")] IReadOnlyList<FilterOffer> Offers);
